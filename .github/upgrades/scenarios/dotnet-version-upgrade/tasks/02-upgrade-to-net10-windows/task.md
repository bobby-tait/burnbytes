# 02-upgrade-to-net10-windows: Upgrade project TFM and fix breaking changes

Change the `TargetFramework` in `Burnbytes.csproj` from `net48` to `net10.0-windows`. The `-windows` suffix is required because WinForms (`System.Windows.Forms`) and GDI+ (`System.Drawing`) are Windows-specific APIs included in the Windows TFM; no Windows Compatibility Pack is needed.

The assessment identified 1,900 issues across three areas: **1,720 WinForms binary-incompatible APIs** (most resolve automatically after recompilation against the new TFM — the old .NET Framework binaries are simply incompatible with net10.0), **172 GDI+/System.Drawing source-incompatible APIs** (some require code changes where method signatures or types changed), and **2 Legacy Configuration System usages** plus **1 behavioral change**. All API changes are resolved inline — no stubs or deferred work. Key research starting points: `System.Drawing` breaking changes between .NET Framework and .NET 10, `System.Configuration.ConfigurationManager` availability on net10.0-windows (it is available via the `System.Configuration.ConfigurationManager` NuGet package if needed), and any WinForms designer-generated code that references removed APIs.

**Done when**: `TargetFramework` is `net10.0-windows`, solution builds with 0 errors, 0 warnings, and all 1,900 assessed issues are resolved or confirmed non-applicable.

---

## Research Findings

### Project file changes
- `TargetFramework`: `net48` → `net10.0-windows`
- Removed: `ImportWindowsDesktopTargets` (not needed on modern .NET — implicit in Windows TFM)
- Removed: `GenerateResourceUsePreserializedResources` (net10.0-windows handles resources natively)
- Removed: explicit framework references (`System.Data.DataSetExtensions`, `Microsoft.CSharp`, `System.Net.Http` — implicit in SDK)
- Removed: `System.Resources.Extensions` NuGet package (only needed for net48 SDK-style build)
- Added: `<ApplicationHighDpiMode>SystemAware</ApplicationHighDpiMode>` (replaces `dpiAware=true` from manifest)

### Assessed issues resolution
- **1720 Api.0001 (WinForms binary-incompatible)**: All resolved — standard WinForms types (`Button`, `Label`, `PictureBox`, etc.) are fully present in `net10.0-windows`, binary incompatibility resolves on recompilation
- **172 Api.0002 (GDI+ source-incompatible)**: `System.Drawing.Image`, `Font`, `FontStyle`, `GraphicsUnit` — all present in `net10.0-windows`; `System.Configuration.ApplicationSettingsBase` — present in `net10.0-windows` Windows Desktop compatibility layer (no extra package needed)
- **2 LegacyConfiguration issues**: `System.Configuration.ApplicationSettingsBase` in `Properties/Settings.Designer.cs` — compiles natively on `net10.0-windows`, no changes needed
- **1 behavioral change (Api.0003)**: `Thread.Abort()` — API exists but throws `PlatformNotSupportedException` at runtime — fixed (see below)

### Code fixes required
1. **CA1416 (227 warnings)** — `[assembly: SupportedOSPlatform("windows")]` missing because `GenerateAssemblyInfo=false`. Fixed by adding `using System.Runtime.Versioning` + `[assembly: SupportedOSPlatform("windows")]` to `Properties/AssemblyInfo.cs`
2. **SYSLIB0006 — `Thread.Abort()` in `Cleaner.cs:175`** — Replaced with cooperative cancellation via existing `_callBacks.Abort` flag
3. **SYSLIB0006 — `Thread.Abort()` in `Scanner.cs:19` and `Scanner.cs:128`** — Removed; thread marked `IsBackground=true` so it terminates automatically on form close
4. **WFO0003 — `dpiAware` in `app.manifest`** — Removed from manifest; replaced by `<ApplicationHighDpiMode>SystemAware</ApplicationHighDpiMode>` in project file
