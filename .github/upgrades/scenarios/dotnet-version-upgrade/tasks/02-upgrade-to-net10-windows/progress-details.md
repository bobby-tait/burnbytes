# Progress Details — 02-upgrade-to-net10-windows

## Summary
Changed `TargetFramework` to `net10.0-windows`. Fixed all 231 warnings (227 CA1416 + 2 SYSLIB0006 + 1 WFO0003). Replaced `Thread.Abort()` with cooperative cancellation. Solution builds with 0 errors, 0 warnings.

## Files Modified
- `src/Burnbytes/Burnbytes.csproj` — TFM changed, project cleaned up
- `src/Burnbytes/Properties/AssemblyInfo.cs` — Added `[assembly: SupportedOSPlatform("windows")]`
- `src/Burnbytes/Forms/Cleaner.cs` — Replaced `Thread.Abort()` with cooperative cancellation
- `src/Burnbytes/Forms/Scanner.cs` — Removed `Thread.Abort()`, set thread as background
- `src/Burnbytes/app.manifest` — Removed `<dpiAware>` element

## Changes Made

### Burnbytes.csproj
- `TargetFramework`: `net48` → `net10.0-windows`
- Removed `ImportWindowsDesktopTargets` (not needed on modern .NET)
- Removed `GenerateResourceUsePreserializedResources` (not needed on net10.0-windows)
- Removed explicit framework `<Reference>` elements (implicit in SDK)
- Removed `System.Resources.Extensions` package reference (only needed for net48)
- Added `<ApplicationHighDpiMode>SystemAware</ApplicationHighDpiMode>`

### Properties/AssemblyInfo.cs (CA1416 — 227 warnings)
`GenerateAssemblyInfo=false` means the SDK doesn't auto-annotate the assembly as Windows-only.
Added `[assembly: SupportedOSPlatform("windows")]` to tell the CA1416 analyzer this assembly runs only on Windows.

### Forms/Cleaner.cs (SYSLIB0006 — Thread.Abort)
`Thread.Abort()` throws `PlatformNotSupportedException` on .NET 5+.
Replaced with cooperative cancellation using the already-present `_callBacks.Abort` flag.

### Forms/Scanner.cs (SYSLIB0006 — Thread.Abort x2)
Two `Thread.Abort()` calls replaced:
- `OnFormClosed`: removed the abort — thread is now marked as background (`IsBackground = true`), so it terminates automatically when the application exits
- `BtnCancel_Click`: removed `_thread?.Abort()`, now just calls `Close()`
- Added `_thread.IsBackground = true` in `Run()` before `SetApartmentState`

### app.manifest (WFO0003)
Removed `<dpiAware>true</dpiAware>` from `<windowsSettings>`. DPI mode now configured via `ApplicationHighDpiMode` project property (equivalent to original `SystemAware`).

## Build Result
```
Build succeeded.
	0 Warning(s)
	0 Error(s)
```
TFM: `net10.0-windows` | Tool: `dotnet build --no-incremental` (Debug)

## Assessment Issue Resolution
| Category | Count | Resolution |
|----------|-------|------------|
| Api.0001 WinForms binary-incompatible | 1720 | Resolved by recompilation — all standard WinForms APIs present in net10.0-windows |
| Api.0002 GDI+/System.Drawing | 172 | Resolved — natively included in net10.0-windows |
| Api.0002 ApplicationSettingsBase | 2 | Resolved — available in Windows Desktop compatibility layer |
| Api.0002 Thread.Abort | 1 | Fixed inline — cooperative cancellation |
| Api.0003 behavioral change | 1 | Thread.Abort behavioral change addressed above |
| Project.0001 SDK-style | 1 | Completed in task 01 |
| Project.0002 TFM change | 1 | Completed in this task |
