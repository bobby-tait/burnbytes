using System.Collections.Generic;

namespace Burnbytes;

/// <summary>
/// Represents the JSON configuration file schema for burnbytes.
/// </summary>
internal sealed class CleanupConfig
{
    /// <summary>Drive letter to target, e.g. "C:\".</summary>
    public string? Drive { get; set; }

    /// <summary>When true, all available handlers are selected regardless of <see cref="Handlers"/>.</summary>
    public bool All { get; set; }

    /// <summary>
    /// List of handler names to clean. Each entry may match the handler's registry
    /// name (DefaultName) or its display name, case-insensitively.
    /// </summary>
    public List<string>? Handlers { get; set; }

    /// <summary>When true, persist handler selections to the registry (requires administrator).</summary>
    public bool SaveState { get; set; }

    /// <summary>When true, report potential savings without deleting any files.</summary>
    public bool DryRun { get; set; }
}
