# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
  - [Binding Redirect Configuration](#binding-redirect-configuration)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [Burnbytes\Burnbytes.csproj](#burnbytesburnbytescsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 1 | All require upgrade |
| Total NuGet Packages | 0 | All compatible |
| Total Code Files | 32 |  |
| Total Code Files with Incidents | 14 |  |
| Total Lines of Code | 2612 |  |
| Total Number of Issues | 1900 |  |
| Estimated LOC to modify | 1898+ | at least 72.7% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [Burnbytes\Burnbytes.csproj](#burnbytesburnbytescsproj) | net48 | 🟡 Medium | 0 | 1898 | 0 | 1898+ | ClassicWinForms, Sdk Style = False |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 0 | 0.0% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 0 | 0.0% |
| ***Total NuGet Packages*** | ***0*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 1720 | High - Require code changes |
| 🟡 Source Incompatible | 177 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 1 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 2137 |  |
| ***Total APIs Analyzed*** | ***4035*** |  |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| Windows Forms | 1720 | 90.6% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |
| GDI+ / System.Drawing | 172 | 9.1% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| Legacy Configuration System | 2 | 0.1% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:System.Windows.Forms.Label | 225 | 11.9% | Binary Incompatible |
| T:System.Windows.Forms.AnchorStyles | 102 | 5.4% | Binary Incompatible |
| T:System.Windows.Forms.Button | 101 | 5.3% | Binary Incompatible |
| T:System.Windows.Forms.Panel | 51 | 2.7% | Binary Incompatible |
| T:System.Windows.Forms.ListView | 42 | 2.2% | Binary Incompatible |
| P:System.Windows.Forms.Control.Name | 41 | 2.2% | Binary Incompatible |
| T:System.Windows.Forms.DialogResult | 39 | 2.1% | Binary Incompatible |
| T:System.Windows.Forms.LinkLabel | 38 | 2.0% | Binary Incompatible |
| P:System.Windows.Forms.Control.Size | 36 | 1.9% | Binary Incompatible |
| T:System.Windows.Forms.Control.ControlCollection | 35 | 1.8% | Binary Incompatible |
| P:System.Windows.Forms.Control.Controls | 35 | 1.8% | Binary Incompatible |
| M:System.Windows.Forms.Control.ControlCollection.Add(System.Windows.Forms.Control) | 35 | 1.8% | Binary Incompatible |
| P:System.Windows.Forms.Control.Location | 35 | 1.8% | Binary Incompatible |
| T:System.Drawing.FontStyle | 34 | 1.8% | Source Incompatible |
| P:System.Windows.Forms.Control.TabIndex | 33 | 1.7% | Binary Incompatible |
| T:System.Drawing.Font | 32 | 1.7% | Source Incompatible |
| T:System.Drawing.GraphicsUnit | 28 | 1.5% | Source Incompatible |
| P:System.Windows.Forms.Label.Text | 27 | 1.4% | Binary Incompatible |
| T:System.Windows.Forms.PictureBox | 25 | 1.3% | Binary Incompatible |
| T:System.Windows.Forms.FlatStyle | 24 | 1.3% | Binary Incompatible |
| T:System.Windows.Forms.CheckBox | 24 | 1.3% | Binary Incompatible |
| T:System.Windows.Forms.ProgressBar | 20 | 1.1% | Binary Incompatible |
| T:System.Windows.Forms.ToolStripMenuItem | 20 | 1.1% | Binary Incompatible |
| M:System.Windows.Forms.Label.#ctor | 17 | 0.9% | Binary Incompatible |
| T:System.Windows.Forms.ComboBox | 17 | 0.9% | Binary Incompatible |
| P:System.Windows.Forms.Control.Anchor | 16 | 0.8% | Binary Incompatible |
| T:System.Windows.Forms.AutoScaleMode | 15 | 0.8% | Binary Incompatible |
| F:System.Drawing.GraphicsUnit.Point | 14 | 0.7% | Source Incompatible |
| M:System.Drawing.Font.#ctor(System.String,System.Single,System.Drawing.FontStyle,System.Drawing.GraphicsUnit,System.Byte) | 14 | 0.7% | Source Incompatible |
| P:System.Windows.Forms.Label.AutoSize | 13 | 0.7% | Binary Incompatible |
| T:System.Windows.Forms.ColumnHeader | 13 | 0.7% | Binary Incompatible |
| P:System.Windows.Forms.Control.Font | 13 | 0.7% | Binary Incompatible |
| T:System.Drawing.Icon | 13 | 0.7% | Source Incompatible |
| T:System.Windows.Forms.FormStartPosition | 12 | 0.6% | Binary Incompatible |
| F:System.Windows.Forms.AnchorStyles.Right | 12 | 0.6% | Binary Incompatible |
| T:System.Windows.Forms.ContextMenuStrip | 11 | 0.6% | Binary Incompatible |
| F:System.Windows.Forms.AnchorStyles.Left | 11 | 0.6% | Binary Incompatible |
| F:System.Windows.Forms.AnchorStyles.Top | 11 | 0.6% | Binary Incompatible |
| P:System.Windows.Forms.Form.Text | 10 | 0.5% | Binary Incompatible |
| T:System.Windows.Forms.MessageBoxIcon | 10 | 0.5% | Binary Incompatible |
| T:System.Windows.Forms.MessageBoxButtons | 10 | 0.5% | Binary Incompatible |
| P:System.Windows.Forms.Control.ForeColor | 10 | 0.5% | Binary Incompatible |
| F:System.Drawing.FontStyle.Regular | 10 | 0.5% | Source Incompatible |
| T:System.Windows.Forms.FormBorderStyle | 9 | 0.5% | Binary Incompatible |
| F:System.Windows.Forms.AnchorStyles.Bottom | 9 | 0.5% | Binary Incompatible |
| T:System.Drawing.ContentAlignment | 9 | 0.5% | Source Incompatible |
| P:System.Windows.Forms.Control.BackColor | 9 | 0.5% | Binary Incompatible |
| T:System.Windows.Forms.Application | 9 | 0.5% | Binary Incompatible |
| M:System.Windows.Forms.Control.ResumeLayout(System.Boolean) | 8 | 0.4% | Binary Incompatible |
| P:System.Windows.Forms.ButtonBase.Text | 8 | 0.4% | Binary Incompatible |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>⚙️&nbsp;Burnbytes.csproj</b><br/><small>net48</small>"]
    click P1 "#burnbytesburnbytescsproj"

```

## Project Details

<a id="burnbytesburnbytescsproj"></a>
### Burnbytes\Burnbytes.csproj

#### Project Info

- **Current Target Framework:** net48
- **Proposed Target Framework:** net10.0-windows
- **SDK-style**: False
- **Project Kind:** ClassicWinForms
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 39
- **Number of Files with Incidents**: 14
- **Lines of Code**: 2612
- **Estimated LOC to modify**: 1898+ (at least 72.7% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["Burnbytes.csproj"]
        MAIN["<b>⚙️&nbsp;Burnbytes.csproj</b><br/><small>net48</small>"]
        click MAIN "#burnbytesburnbytescsproj"
    end

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 1720 | High - Require code changes |
| 🟡 Source Incompatible | 177 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 1 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 2137 |  |
| ***Total APIs Analyzed*** | ***4035*** |  |

#### Project Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| Legacy Configuration System | 2 | 0.1% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |
| GDI+ / System.Drawing | 172 | 9.1% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| Windows Forms | 1720 | 90.6% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |

