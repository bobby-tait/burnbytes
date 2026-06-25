# C# Language Modernization Assessment
**Project**: Burnbytes (`src/Burnbytes/Burnbytes.csproj`)  
**Current C# version**: C# 14 (inferred from `net10.0-windows`)  
**Scan date**: 2025-07-01  

---

## Breaking-Change Pre-flight ✅

| Risk | Result | Notes |
|------|--------|-------|
| `field` identifier clashes (C# 14) | **None found** | Safe to apply C# 14 features |
| `extension` identifier clashes (C# 14) | **None found** | Safe |

No breaking changes from C# 8–14 affect this codebase.

---

## Finding Summary

| Category | Rule / Feature | Files | Occurrences | Fix method |
|----------|---------------|-------|-------------|------------|
| **Always-apply (dotnet format)** | IDE0063 – using declarations | CleanupApi.cs, Program.cs | 4 | `dotnet format` |
| **Always-apply (dotnet format)** | IDE0057 – range operator for substring | Cleaner.cs | 2 | `dotnet format` |
| **Always-apply (dotnet format)** | IDE0090 – target-typed new | Cleaner.cs, CleanupApi.cs | 2 | `dotnet format` |
| **Always-apply (dotnet format)** | IDE0300 – collection expression | HandlerChoice.cs | 1 | `dotnet format` |
| **Recommend (LLM + editorconfig)** | IDE0161 – file-scoped namespaces | 30 of 32 files | 30 | Add `.editorconfig` rule + `dotnet format` |
| **Recommend (LLM)** | Pattern matching: `is null` / `is not null` | Multiple | 17 `if (x != null)` checks | LLM edits |
| **Opt-in** | Switch expressions (IDE0066) | HandlerChoice.cs, Extensions.cs | 2 switch statements | LLM edits |
| **Opt-in** | Expression-bodied members | FormBase.cs, small helpers | Several 1-line getters | LLM edits |

**Total mechanical changes**: ~9 locations across 4 files  
**Total recommended changes**: ~47 additional locations (30 namespace + 17 null-checks)

---

## Detailed Findings

### 1. `dotnet format` – Mechanical (always safe, no review needed)

These are confirmed by `dotnet format --verify-no-changes` flagging them.

#### IDE0063 – using declarations (C# 8)
Replace `using (...)` block with a `using` declaration (compiler disposes at end of scope).

| File | Line | Detail |
|------|------|--------|
| `Core/CleanupApi.cs` | 158 | `using (...)` block |
| `Core/CleanupApi.cs` | 196 | `using (...)` block |
| `Program.cs` | 51 | `using (...)` block |
| `Program.cs` | 64 | `using (...)` block |

#### IDE0057 – Range operator (C# 8)
Replace `.Substring(start)` with range indexer `[start..]`.

| File | Line | Detail |
|------|------|--------|
| `Forms/Cleaner.cs` | 93 | `Substring(...)` call |
| `Forms/Cleaner.cs` | 104 | `Substring(...)` call |

#### IDE0090 – Target-typed new (C# 9)
Replace `new SomeType(...)` with `new(...)` when type is evident from context.

| File | Line | Detail |
|------|------|--------|
| `Forms/Cleaner.cs` | 101 | `new` expression |
| `Core/CleanupApi.cs` | 132 | `new` expression |

#### IDE0300 – Collection expression (C# 12)
Replace `new [] { ... }` or collection initialiser with `[...]` syntax.

| File | Line | Detail |
|------|------|--------|
| `Forms/HandlerChoice.cs` | 145 | Collection initialisation |

---

### 2. File-scoped namespaces (IDE0161, C# 10) — Recommended

**30 out of 32 files** still use block-scoped namespaces. Converting saves one indentation level across the entire codebase.

**How to apply**: Add one line to an `.editorconfig` file, then run `dotnet format`.

```ini
# .editorconfig entry to add
[*.cs]
csharp_style_namespace_declarations = file_scoped:suggestion
```

Then:
```bash
dotnet format src/Burnbytes.sln --diagnostics IDE0161 --severity info
```

> Designer.cs files are excluded from edits automatically by dotnet format.

---

### 3. Pattern matching – Recommended (C# 8–9)

17 `if (x != null)` / `if (x == null)` guards found. Converting to `is not null` / `is null` patterns improves clarity and aligns with C# idioms.

Example transformation:
```csharp
// Before
if (_callBacks != null) { ... }

// After
if (_callBacks is not null) { ... }
```

These are in `Cleaner.cs`, `Scanner.cs`, `CleanupApi.cs`, `HandlerChoice.cs`, and related files.

---

### 4. Switch expressions — Opt-in (C# 8)

2 `switch` statements found (in `HandlerChoice.cs` and `Extensions.cs`). These may be convertible to switch expressions, but require inspection to confirm all arms return a value.

---

### 5. Expression-bodied members — Opt-in (C# 6+)

Several short property getters and 1-line methods exist in `FormBase.cs`, `DriveSelection.cs`, and small helpers. These can use `=>` expression body syntax. Low priority; subjective style.

---

## Not Applicable

| Feature | Reason skipped |
|---------|---------------|
| Records / init-only setters | Types are WinForms `Form` subclasses or COM interop structs — not suitable |
| Primary constructors (C# 12) | Classes have complex constructor bodies with multiple assignments |
| Raw string literals (C# 11) | Only 3 escaped string occurrences; low value |
| UTF-8 literals (C# 11) | No byte[] string scenarios found |
| `Lock` type (C# 13) | No `readonly object _lock` fields found |
| Top-level statements | Entry point is WinForms `Application.Run` inside a class — not a candidate |
| C# 14 `field` keyword | Backing fields present but auto-properties are not complex enough to benefit |
| Global usings | Already clean; project is single-namespace |

---

## Recommended Execution Order

1. **Run `dotnet format`** for the 9 mechanical IDE0063/IDE0057/IDE0090/IDE0300 fixes → ~4 files changed
2. **Add `.editorconfig` + run `dotnet format`** for IDE0161 file-scoped namespaces → ~30 files changed
3. **LLM edits** for `is null` / `is not null` pattern matching → ~17 locations
4. (Optional) Switch expressions and expression-bodied members if desired

Each step should be followed by `dotnet build` to confirm zero errors and warnings.

---

## C# 14 Safety Verdict

✅ **No breaking changes identified.** The codebase does not use `field` or `extension` as identifier names, so upgrading to C# 14 features is safe.
