# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade `Burnbytes` from .NET Framework 4.8 to .NET 10 (net10.0-windows)
**Scope**: Single WinForms desktop project — straightforward All-at-Once upgrade

### Selected Strategy
**All-At-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: 1 project targeting net48 (WinForms), no dependency graph to manage, no NuGet packages to conflict.

---

## Tasks

### 01-prerequisites-and-sdk-conversion: Verify prerequisites and convert project to SDK-style

Verify that the .NET 10 SDK is installed and compatible with any `global.json` pin in the repository. Then convert `Burnbytes\Burnbytes.csproj` from its current old-style (ToolsVersion) format to SDK-style — staying on `net48` — before the TFM change in the next task. SDK conversion and TFM upgrade are always separate tasks because they have different failure modes: conversion is a structural change to the project file, while TFM upgrade changes the API surface and produces compilation errors.

The conversion should use the `convert_project_to_sdk_style` tool and must preserve all existing references, embedded resources, designer files, and app settings. After conversion, verify that the solution builds cleanly on `net48` before proceeding.

**Done when**: `Burnbytes.csproj` is SDK-style, solution builds without errors on `net48`, and `global.json` (if present) does not block the .NET 10 SDK.

---

### 02-upgrade-to-net10-windows: Upgrade project TFM and fix breaking changes

Change the `TargetFramework` in `Burnbytes.csproj` from `net48` to `net10.0-windows`. The `-windows` suffix is required because WinForms (`System.Windows.Forms`) and GDI+ (`System.Drawing`) are Windows-specific APIs included in the Windows TFM; no Windows Compatibility Pack is needed.

The assessment identified 1,900 issues across three areas: **1,720 WinForms binary-incompatible APIs** (most resolve automatically after recompilation against the new TFM — the old .NET Framework binaries are simply incompatible with net10.0), **172 GDI+/System.Drawing source-incompatible APIs** (some require code changes where method signatures or types changed), and **2 Legacy Configuration System usages** plus **1 behavioral change**. All API changes are resolved inline — no stubs or deferred work. Key research starting points: `System.Drawing` breaking changes between .NET Framework and .NET 10, `System.Configuration.ConfigurationManager` availability on net10.0-windows (it is available via the `System.Configuration.ConfigurationManager` NuGet package if needed), and any WinForms designer-generated code that references removed APIs.

**Done when**: `TargetFramework` is `net10.0-windows`, solution builds with 0 errors, 0 warnings, and all 1,900 assessed issues are resolved or confirmed non-applicable.

---

### 03-final-validation: Validate the upgraded solution

Confirm the upgraded solution is in a clean, releasable state. Run a full solution build from a clean checkout (no incremental artifacts) to catch any issues missed during the per-task builds. If any test projects exist, run the full test suite. Document any follow-up work deferred from this upgrade — specifically: enabling nullable reference types (deferred by choice), any behavioral changes discovered at runtime, and any cross-platform considerations if portability becomes a future goal.

**Done when**: Solution builds cleanly with 0 errors and 0 warnings on a clean build, all tests pass (if present), and a brief deferred-work note is recorded.
