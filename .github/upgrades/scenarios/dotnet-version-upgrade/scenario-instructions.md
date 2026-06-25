# .NET Version Upgrade

## Strategy
**Selected**: All-at-Once
**Rationale**: Single WinForms project, no dependency graph, no NuGet packages.

### Execution Constraints
- Single atomic upgrade — SDK conversion and TFM upgrade are separate tasks, never merged
- All API breaking changes resolved inline (Fix Inline); no stubs or deferred work
- net10.0-windows TFM required (WinForms + GDI+ are Windows-specific)
- Full solution build must pass with 0 errors and 0 warnings at each task completion

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net10.0-windows
- **Commit Strategy**: Single Commit at End

## Upgrade Options
- **Upgrade Strategy**: All-at-Once
- **Project Approach**: In-place
- **Unsupported API Handling**: Fix Inline
- **Windows Native APIs**: No Compatibility Pack
- **Nullable Reference Types**: Leave Disabled

## Source Control
- **Source Branch**: main
- **Working Branch**: upgrade-dotnet-10
- **Commit Strategy**: After Each Task
- **Branch Sync**: Auto (Merge)
