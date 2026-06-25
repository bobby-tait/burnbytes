# Progress Details — 01-prerequisites-and-sdk-conversion

## Summary
Converted `Burnbytes.csproj` from old-style (ToolsVersion) to SDK-style format. Applied one post-conversion fix for WinForms `.resx` resources.

## Files Modified
- `src/Burnbytes/Burnbytes.csproj` — converted to SDK-style; added `GenerateResourceUsePreserializedResources` and `System.Resources.Extensions` package

## Changes Made

### SDK Conversion
- `Burnbytes.csproj` converted to SDK-style via `convert_project_to_sdk_style` tool
- Old-style `<Project ToolsVersion=...>` replaced with `<Project Sdk="Microsoft.NET.Sdk">`
- Redundant assembly references removed (now implicit in SDK)
- `packages.config` removed (none existed — no NuGet packages were in use)
- Remaining explicit references kept: `System.Data.DataSetExtensions`, `Microsoft.CSharp`, `System.Net.Http`

### Post-Conversion Fix (MSB3822 / MSB3823)
Building a SDK-style .NET Framework WinForms project with the .NET 10 SDK causes `MSB3823` / `MSB3822` errors when `.resx` files contain non-string resources (icons, images). Fix:
- Added `<GenerateResourceUsePreserializedResources>true</GenerateResourceUsePreserializedResources>`
- Added `<PackageReference Include="System.Resources.Extensions" Version="8.0.0" />`

This package reference is only needed for the `net48` build phase — can be removed in task 02 when TFM changes to `net10.0-windows`.

## Build Result
```
Build succeeded.
	0 Warning(s)
	0 Error(s)
```
TFM: `net48` | Tool: `dotnet build` (Debug)

## Prerequisites Verified
- .NET 10 SDK: installed and compatible
- global.json: not present
