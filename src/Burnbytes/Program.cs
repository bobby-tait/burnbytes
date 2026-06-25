using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text.Json;

namespace Burnbytes;

internal static class Program
{
    // -------------------------------------------------------------------------
    // Entry point
    // -------------------------------------------------------------------------

    [STAThread]
    private static int Main(string[] args)
    {
        if (Environment.OSVersion.Version.Build < 9200)
        {
            Console.Error.WriteLine("This tool requires Windows 8 or later.");
            return 1;
        }

        // --- scan sub-command -------------------------------------------------
        var scanDriveOption = new Option<string?>("--drive")
        {
            Description = "Target drive letter, e.g. C:\\ (auto-detected when only one fixed drive exists)"
        };

        var scanCommand = new Command("scan", "List available cleanup handlers and their estimated savings");
        scanCommand.Options.Add(scanDriveOption);
        scanCommand.SetAction(parseResult =>
            ScanHandler(parseResult.GetValue(scanDriveOption)));

        // --- clean sub-command ------------------------------------------------
        var cleanDriveOption = new Option<string?>("--drive")
        {
            Description = "Target drive letter, e.g. C:\\ (auto-detected when only one fixed drive exists)"
        };

        var handlersOption = new Option<string[]>("--handlers")
        {
            Description = "One or more handler names to clean (display name or registry name, case-insensitive)",
            AllowMultipleArgumentsPerToken = true
        };

        var allOption = new Option<bool>("--all")
        {
            Description = "Clean all available handlers"
        };

        var configOption = new Option<string?>("--config")
        {
            Description = "Path to a JSON configuration file"
        };

        var saveStateOption = new Option<bool>("--save-state")
        {
            Description = "Persist handler selections to the registry (requires administrator)"
        };

        var dryRunOption = new Option<bool>("--dry-run")
        {
            Description = "Report potential savings without deleting any files"
        };

        var cleanCommand = new Command("clean", "Run disk cleanup for selected handlers");
        cleanCommand.Options.Add(cleanDriveOption);
        cleanCommand.Options.Add(handlersOption);
        cleanCommand.Options.Add(allOption);
        cleanCommand.Options.Add(configOption);
        cleanCommand.Options.Add(saveStateOption);
        cleanCommand.Options.Add(dryRunOption);
        cleanCommand.SetAction(parseResult =>
            CleanHandler(
                parseResult.GetValue(cleanDriveOption),
                parseResult.GetValue(handlersOption) ?? [],
                parseResult.GetValue(allOption),
                parseResult.GetValue(configOption),
                parseResult.GetValue(saveStateOption),
                parseResult.GetValue(dryRunOption)));

        // --- list sub-command ------------------------------------------------
        var listDriveOption = new Option<string?>("--drive")
        {
            Description = "Target drive letter, e.g. C:\\ (auto-detected when only one fixed drive exists)"
        };

        var listCommand = new Command("list", "Show all registered cleanup handlers with status and description");
        listCommand.Options.Add(listDriveOption);
        listCommand.SetAction(parseResult =>
            ListHandler(parseResult.GetValue(listDriveOption)));

        // --- root command -----------------------------------------------------
        var rootCommand = new RootCommand("Burnbytes disk cleanup utility");
        rootCommand.Subcommands.Add(scanCommand);
        rootCommand.Subcommands.Add(listCommand);
        rootCommand.Subcommands.Add(cleanCommand);

        return rootCommand.Parse(args).Invoke();
    }

    // -------------------------------------------------------------------------
    // Command handlers
    // -------------------------------------------------------------------------

    private static void ListHandler(string? drive)
    {
        if (!TryResolveDrive(drive, out var driveStrings))
            return;

        bool isAdmin = IsAdministrator();

        Console.WriteLine($"Enumerating cleanup handlers on {driveStrings.Name} ...");
        if (!isAdmin)
            Console.WriteLine("(Running without administrator — handlers that require elevation will show as unavailable)");
        else
            Console.WriteLine("(Running as administrator — 'Admin' field shows n/a; elevated session masks per-handler requirements)");
        Console.WriteLine();

        var handlers = CleanupEngine.ListAll(driveStrings.Letter);

        int countAvail     = handlers.Count(h => h.CanUtilize);
        int countAdmin     = handlers.Count(h => h.RequiresElevation);
        int countUnavail   = handlers.Count(h => !h.InitSucceeded && !h.RequiresElevation);

        Console.WriteLine($"Found {handlers.Count} registered handler(s): " +
                          $"{countAvail} available, {countAdmin} require admin, {countUnavail} unavailable.");
        Console.WriteLine();

        for (int i = 0; i < handlers.Count; i++)
        {
            var h = handlers[i];

            Console.WriteLine($"[{i + 1}/{handlers.Count}] {h.DisplayName}");
            Console.WriteLine($"  Registry:   {h.RegistryName}");

            // Available / status
            string availStr;
            if (h.CanUtilize)
                availStr = h.BytesUsed > 0 ? $"yes  ({h.BytesUsed.ToReadableString()})" : "yes  (empty)";
            else if (h.RequiresElevation)
                availStr = "no   (requires administrator)";
            else if (h.InitHResult == HandlerProbeResult.HResult_ComCreateFailed)
                availStr = "no   (COM class not registered)";
            else
                availStr = $"no   (HRESULT 0x{h.InitHResult:X8})";
            Console.WriteLine($"  Available:  {availStr}");

            // Admin required
            string adminStr;
            if (h.RequiresElevation)
                adminStr = "yes";
            else if (isAdmin)
                adminStr = "n/a";
            else
                adminStr = "no";
            Console.WriteLine($"  Admin:      {adminStr}");

            // Last selected
            Console.WriteLine($"  Last run:   {(h.SelectedLastRun ? "selected" : "not selected")}");

            // Description
            if (!string.IsNullOrWhiteSpace(h.Description))
                Console.WriteLine($"  Desc:       {h.Description}");

            Console.WriteLine();
        }
    }

    private static void ScanHandler(string? drive)
    {
        if (!TryResolveDrive(drive, out var driveStrings))
            return;

        Console.WriteLine($"Scanning cleanup handlers on {driveStrings.Name} ...");
        Console.WriteLine();

        var handlers = CleanupEngine.Scan(
            driveStrings.Letter,
            onProgress: (name, current, total) =>
                Console.Write($"\r  [{current,3}/{total}] {name,-55}"));

        Console.WriteLine();
        Console.WriteLine();

        if (handlers.Count == 0)
        {
            Console.WriteLine("No cleanup handlers found.");
            return;
        }

        int nameWidth = Math.Max(handlers.Max(h => (h.DisplayName ?? string.Empty).Length) + 2, 10);

        Console.WriteLine($"  {"Handler".PadRight(nameWidth)}  {"Savings",10}  Registry Name");
        Console.WriteLine($"  {new string('-', nameWidth)}  {new string('-', 10)}  {new string('-', 30)}");

        foreach (var h in handlers)
            Console.WriteLine($"  {(h.DisplayName ?? h.DefaultName).PadRight(nameWidth)}  {h.BytesUsed.ToReadableString(),10}  {h.DefaultName}");

        Console.WriteLine();
        Console.WriteLine($"Total potential savings: {handlers.Sum(h => h.BytesUsed).ToReadableString()}");
    }

    private static void CleanHandler(
        string? drive,
        string[] handlers,
        bool all,
        string? configPath,
        bool saveState,
        bool dryRun)
    {
        // --- load JSON config (if provided) -----------------------------------
        CleanupConfig? config = null;
        if (configPath is not null)
        {
            if (!File.Exists(configPath))
            {
                Console.Error.WriteLine($"Config file not found: {configPath}");
                return;
            }
            config = JsonSerializer.Deserialize<CleanupConfig>(
                File.ReadAllText(configPath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        // --- merge CLI args with config values --------------------------------
        string? effectiveDrive      = drive ?? config?.Drive;
        bool    effectiveAll        = all   || (config?.All ?? false);
        string[]effectiveHandlers   = handlers is { Length: > 0 }
                                        ? handlers
                                        : config?.Handlers?.ToArray() ?? [];
        bool    effectiveSaveState  = saveState  || (config?.SaveState ?? false);
        bool    effectiveDryRun     = dryRun     || (config?.DryRun    ?? false);

        if (!effectiveAll && effectiveHandlers.Length == 0)
        {
            Console.Error.WriteLine("Specify at least one of: --all, --handlers <name>, or --config <file>.");
            return;
        }

        if (effectiveSaveState && !IsAdministrator())
            Console.WriteLine("Warning: not running as administrator — --save-state will be skipped.");

        if (!TryResolveDrive(effectiveDrive, out var driveStrings))
            return;

        // --- scan -------------------------------------------------------------
        Console.Write($"Scanning cleanup handlers on {driveStrings.Name} ...");
        var allHandlers = CleanupEngine.Scan(driveStrings.Letter);
        Console.WriteLine($" {allHandlers.Count} found.");
        Console.WriteLine();

        // --- filter -----------------------------------------------------------
        List<CleanupHandler> selected;
        if (effectiveAll)
        {
            selected = allHandlers;
        }
        else
        {
            selected = allHandlers
                .Where(h => effectiveHandlers.Any(name =>
                    string.Equals(h.DefaultName, name, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(h.DisplayName, name, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            foreach (var name in effectiveHandlers.Where(name =>
                !allHandlers.Any(h =>
                    string.Equals(h.DefaultName, name, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(h.DisplayName, name, StringComparison.OrdinalIgnoreCase))))
            {
                Console.WriteLine($"Warning: handler not found — \"{name}\"");
            }
        }

        if (selected.Count == 0)
        {
            Console.WriteLine("No matching handlers to clean.");
            return;
        }

        if (effectiveDryRun)
            Console.WriteLine("[Dry run — no files will be deleted]");

        Console.WriteLine($"{"Handler",-52} {"Savings",10}");
        Console.WriteLine($"{new string('-', 52)} {new string('-', 10)}");

        long freed = CleanupEngine.Clean(
            selected,
            driveStrings.Letter,
            saveState:  effectiveSaveState && IsAdministrator(),
            dryRun:     effectiveDryRun,
            onHandlerStart:    h  => Console.Write($"{h.DisplayName ?? h.DefaultName,-52} "),
            onHandlerComplete: h  => Console.WriteLine($"{h.BytesUsed.ToReadableString(),10}"));

        Console.WriteLine();
        Console.WriteLine(
            effectiveDryRun
                ? $"Potential savings: {freed.ToReadableString()}"
                : $"Space freed:       {freed.ToReadableString()}");
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static bool TryResolveDrive(string? driveLetter, out DriveStrings result)
    {
        result = null!;
        var available = LoadAvailableDrives();

        if (available.Count == 0)
        {
            Console.Error.WriteLine("No fixed drives found.");
            return false;
        }

        if (driveLetter is not null)
        {
            string normalized = driveLetter.TrimEnd('\\') + "\\";
            result = available.FirstOrDefault(d =>
                string.Equals(d.Letter, normalized, StringComparison.OrdinalIgnoreCase))!;

            if (result is null)
            {
                Console.Error.WriteLine($"Drive '{driveLetter}' not found or is not a fixed drive.");
                Console.Error.WriteLine("Available fixed drives:");
                foreach (var d in available)
                    Console.Error.WriteLine($"  {d.Letter}  {d.Name}");
                return false;
            }
        }
        else if (available.Count == 1)
        {
            result = available[0];
        }
        else
        {
            Console.Error.WriteLine("Multiple fixed drives found. Specify --drive:");
            foreach (var d in available)
                Console.Error.WriteLine($"  {d.Letter}  {d.Name}");
            return false;
        }

        return true;
    }

    private static List<DriveStrings> LoadAvailableDrives()
    {
        var drives = new List<DriveStrings>();
        foreach (var di in DriveInfo.GetDrives())
        {
            if (di.DriveType == DriveType.Fixed)
                drives.Add(new DriveStrings
                {
                    Name   = $"{di.VolumeLabel} ({di.Name.TrimEnd('\\')})",
                    Letter = di.Name
                });
        }
        return drives;
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
