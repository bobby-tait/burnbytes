# 01-prerequisites-and-sdk-conversion: Verify prerequisites and convert project to SDK-style

Verify that the .NET 10 SDK is installed and compatible with any `global.json` pin in the repository. Then convert `Burnbytes\Burnbytes.csproj` from its current old-style (ToolsVersion) format to SDK-style — staying on `net48` — before the TFM change in the next task. SDK conversion and TFM upgrade are always separate tasks because they have different failure modes: conversion is a structural change to the project file, while TFM upgrade changes the API surface and produces compilation errors.

The conversion should use the `convert_project_to_sdk_style` tool and must preserve all existing references, embedded resources, designer files, and app settings. After conversion, verify that the solution builds cleanly on `net48` before proceeding.

**Done when**: `Burnbytes.csproj` is SDK-style, solution builds without errors on `net48`, and `global.json` (if present) does not block the .NET 10 SDK.

---

## Research Findings

### Prerequisites
- ✅ .NET 10 SDK installed and compatible
- ✅ No `global.json` found — no SDK version pin to worry about

### Conversion
- `Burnbytes.csproj` converted to SDK-style via `convert_project_to_sdk_style`
- Project is a WinForms app (`OutputType=WinExe`, `UseWindowsForms=true`) — non-SDK-style .NET Framework WinForms project

### Post-Conversion Fix Required (MSB3822 / MSB3823)
SDK-style + .NET Framework + WinForms projects with non-string `.resx` resources (icons, images) fail to build with the .NET 10 SDK unless:
1. `<GenerateResourceUsePreserializedResources>true</GenerateResourceUsePreserializedResources>` is set
2. `System.Resources.Extensions` (8.0.0, netstandard2.0-compatible) is added as a `PackageReference`

Both fixes applied. Build is clean (0 errors, 0 warnings) on net48.

**Note for task 02**: `System.Resources.Extensions` package can be removed when upgrading to `net10.0-windows` since the assembly is natively included in the Windows TFM.
