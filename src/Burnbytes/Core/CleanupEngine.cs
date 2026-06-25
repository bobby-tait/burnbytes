using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Burnbytes;

internal static class CleanupEngine
{
    /// <summary>
    /// Discovers all cleanup handlers for the given drive, queries their estimated
    /// space usage, and returns the handlers sorted by priority (highest first).
    /// Handlers that report zero space (and carry the DontShowIfZero flag) are excluded.
    /// </summary>
    internal static List<CleanupHandler> Scan(
        string driveLetter,
        Action<string, int, int>? onProgress = null)
    {
        var handlers = new List<CleanupHandler>();

        using var registryKey = Registry.LocalMachine.OpenSubKey(CleanupApi.VolumeCacheStoreKey, false)!;
        var subKeyNames = registryKey.GetSubKeyNames();

        // A dummy callback is required — some COM handlers crash without one.
        var callBacks = new EmptyVolumeCacheCallBacks();

        for (int i = 0; i < subKeyNames.Length; i++)
        {
            var handler = CleanupApi.InitializeHandler(subKeyNames[i], driveLetter);
            if (handler is null)
                continue;

            onProgress?.Invoke(handler.DisplayName, i + 1, subKeyNames.Length);

            var spaceResult = handler.Instance.GetSpaceUsed(out long spaceUsed, callBacks);

            bool skip = spaceResult < 0
                || (spaceUsed == 0
                    && ((handler.Flags & HandlerFlags.DontShowIfZero) == HandlerFlags.DontShowIfZero
                        || (handler.DataDrivenFlags & DDCFlags.DontShowIfZero) == DDCFlags.DontShowIfZero));

            if (skip)
            {
                try { handler.Instance.Deactivate(out _); } catch { }
                Marshal.FinalReleaseComObject(handler.Instance);
            }
            else
            {
                handler.BytesUsed = spaceUsed;
                handlers.Add(handler);
            }
        }

        CleanupApi.DeactivateHandlers(handlers);
        handlers.Sort((x, y) => y.Priority.CompareTo(x.Priority));
        return handlers;
    }

    /// <summary>
    /// Reinstates and purges each handler in <paramref name="handlers"/>.
    /// Returns the total bytes freed (or bytes that would be freed in a dry run).
    /// </summary>
    internal static long Clean(
        List<CleanupHandler> handlers,
        string driveLetter,
        bool saveState = false,
        bool dryRun = false,
        Action<CleanupHandler>? onHandlerStart = null,
        Action<CleanupHandler, int>? onHandlerProgress = null,
        Action<CleanupHandler>? onHandlerComplete = null)
    {
        CleanupApi.ReinstateHandlers(handlers, driveLetter);

        var callBacks = new EmptyVolumeCacheCallBacks();
        long totalFreed = 0;

        foreach (var handler in handlers)
        {
            onHandlerStart?.Invoke(handler);

            if (!dryRun && handler.PreProcHint is not null)
                RunProcHint(handler.PreProcHint);

            // Subscribe per-handler so the captured variable is correct.
            EventHandler<PurgeProgressChangedEventArgs> progressHandler = (_, e) =>
            {
                if (handler.BytesUsed > 0 && onHandlerProgress is not null)
                {
                    int pct = (int)((double)e.SpaceFreed / handler.BytesUsed * 100);
                    onHandlerProgress(handler, pct);
                }
            };
            callBacks.PurgeProgressChanged += progressHandler;

            int getResult = handler.Instance.GetSpaceUsed(out long newSpaceUsed, callBacks);
            if (getResult >= 0)
            {
                handler.BytesUsed = newSpaceUsed;

                if (!dryRun)
                {
                    int purgeResult = handler.Instance.Purge(handler.BytesUsed, callBacks);

                    // E_ABORT (0x80004004) means the user (or a callback) aborted.
                    if (purgeResult == unchecked((int)0x80004004))
                    {
                        callBacks.PurgeProgressChanged -= progressHandler;
                        break;
                    }

                    if (handler.PostProcHint is not null)
                        RunProcHint(handler.PostProcHint);
                }

                totalFreed += handler.BytesUsed;

                if (saveState && !dryRun)
                    CleanupApi.UpdateHandlerStateFlag(handler);

                onHandlerComplete?.Invoke(handler);
            }

            callBacks.PurgeProgressChanged -= progressHandler;

            try { handler.Instance.Deactivate(out _); } catch { }
            Marshal.FinalReleaseComObject(handler.Instance);

            if (getResult < 0)
                break;
        }

        CleanupApi.DeactivateHandlers(handlers);
        return totalFreed;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static void RunProcHint(string procHint)
    {
        string fileName = GetFirstParam(procHint);
        var p = new Process();
        p.StartInfo.FileName = fileName.Trim('"');
        if (procHint.Length > fileName.Length + 1)
            p.StartInfo.Arguments = procHint[(fileName.Length + 1)..];
        try { p.Start(); p.WaitForExit(); } catch { }
    }

    private static string GetFirstParam(string line)
    {
        char prevChar = '\0', nextChar = '\0', currentChar = '\0';
        bool inString = false;
        for (int i = 0; i < line.Length; i++)
        {
            currentChar = line[i];
            if (i > 0) prevChar = line[i - 1];
            nextChar = i + 1 < line.Length ? line[i + 1] : '\0';
            if (currentChar == '"' && (prevChar == '\0' || prevChar == ' ') && !inString) inString = true;
            if (currentChar == '"' && (nextChar == '\0' || nextChar == ' ') && inString) inString = false;
            if (currentChar == ' ' && !inString) return line[..i];
        }
        return line;
    }

    // ------------------------------------------------------------------
    // list command
    // ------------------------------------------------------------------

    /// <summary>
    /// Probes every handler registered under the VolumeCaches key and returns
    /// the full result for each one, including handlers that fail to initialize.
    /// </summary>
    internal static IReadOnlyList<HandlerProbeResult> ListAll(string driveLetter)
    {
        using var registryKey = Registry.LocalMachine.OpenSubKey(CleanupApi.VolumeCacheStoreKey, false)!;
        var names = registryKey.GetSubKeyNames();
        var results = new List<HandlerProbeResult>(names.Length);

        foreach (var name in names)
            results.Add(CleanupApi.ProbeHandler(name, driveLetter));

        return results;
    }
}
