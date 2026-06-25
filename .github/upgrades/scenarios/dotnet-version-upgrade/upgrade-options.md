# Upgrade Options — Burnbytes

Assessment: 1 project (net48, ClassicWinForms), no NuGet packages, 1900 issues (1720 WinForms binary-incompatible, 172 GDI+, 2 legacy config)

## Strategy

### Upgrade Strategy
Single project with no dependency graph to manage — all-at-once is the appropriate approach.

| Value | Description |
|-------|-------------|
| **All-at-Once** (selected) | Upgrade the single project in one pass. No multi-targeting overhead. |

## Project Structure

### Project Approach
The project is a WinForms desktop application targeting net48 — in-place upgrade is the only viable approach (side-by-side is a web pattern; multi-targeting would only add complexity for a standalone app).

| Value | Description |
|-------|-------------|
| **In-place** (selected) | Upgrade the project file directly: convert to SDK-style and change TFM to net10.0-windows. |

## Compatibility

### Unsupported API Handling
Assessment flags 1720 binary-incompatible WinForms APIs and 177 source-incompatible GDI+ APIs. Most will resolve after recompilation against net10.0-windows; complex changes are fixed inline.

| Value | Description |
|-------|-------------|
| **Fix Inline** (selected) | Resolve every API change in the upgrade task. Simple WinForms/GDI+ replacements are applied directly; no deferred stubs. |
| Defer Complex Changes | Apply simple replacements now, stub complex ones, and create follow-up subtasks. |

### Windows Native APIs
Project uses System.Windows.Forms and System.Drawing (GDI+) extensively. Targeting net10.0-windows natively includes both — the Windows Compatibility Pack is not needed.

| Value | Description |
|-------|-------------|
| **No Compatibility Pack** (selected) | net10.0-windows TFM already includes WinForms and System.Drawing. No additional package required. |
| Windows Compatibility Pack | Adds Microsoft.Windows.Compatibility for Registry, P/Invoke, or other Win32 APIs not in the base TFM. |

## Modernization

### Nullable Reference Types
Assessment shows high issue count (1900) making this migration already demanding. Enabling nullable would add significant noise; better deferred as a follow-up.

| Value | Description |
|-------|-------------|
| **Leave Disabled** (selected) | Do not enable nullable reference types during this upgrade. Enable separately after migration is complete. |
| Enable Nullable Reference Types | Adds `<Nullable>enable</Nullable>` to project file. Surfaces null-safety warnings immediately. |
