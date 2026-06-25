namespace Burnbytes;

/// <summary>
/// Captures the full outcome of probing a single cleanup handler, including
/// handlers that failed to initialize or could not be created at all.
/// </summary>
internal sealed class HandlerProbeResult
{
    // E_ACCESSDENIED (HRESULT 0x80070005)
    internal const int E_ACCESSDENIED = unchecked((int)0x80070005);

    // Sentinel meaning the COM object could not be created (CLSID not registered, etc.)
    internal const int HResult_ComCreateFailed = int.MinValue;

    // -------------------------------------------------------------------------
    // Identity
    // -------------------------------------------------------------------------

    /// <summary>Registry sub-key name under VolumeCaches — use this in --handlers.</summary>
    public string RegistryName { get; init; } = "";

    /// <summary>Localized display name from COM or a registry fallback.</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>Handler description, or <c>null</c> if none was found.</summary>
    public string? Description { get; set; }

    // -------------------------------------------------------------------------
    // Probe results
    // -------------------------------------------------------------------------

    /// <summary>
    /// HRESULT from Initialize / InitializeEx.
    /// <see cref="HResult_ComCreateFailed"/> when the COM object itself could not be instantiated.
    /// </summary>
    public int InitHResult { get; set; } = HResult_ComCreateFailed;

    /// <summary>
    /// HRESULT from GetSpaceUsed.
    /// <c>int.MinValue</c> when not attempted (i.e. init failed).
    /// </summary>
    public int SpaceResult { get; set; } = int.MinValue;

    /// <summary>Estimated bytes recoverable. Valid only when <see cref="InitSucceeded"/> is <c>true</c>.</summary>
    public long BytesUsed { get; set; }

    /// <summary>Flags returned by Initialize / InitializeEx.</summary>
    public HandlerFlags Flags { get; set; }

    /// <summary>
    /// <c>true</c> if this handler was selected during the last disk cleanup run
    /// (StateFlags registry value != 0).
    /// </summary>
    public bool SelectedLastRun { get; set; }

    // -------------------------------------------------------------------------
    // Derived booleans
    // -------------------------------------------------------------------------

    /// <summary>Init returned S_OK (0).</summary>
    public bool InitSucceeded => InitHResult == 0;

    /// <summary>Init returned E_ACCESSDENIED — the handler requires administrator privileges.</summary>
    public bool RequiresElevation => InitHResult == E_ACCESSDENIED;

    /// <summary>Handler initialized and GetSpaceUsed succeeded (space may still be zero).</summary>
    public bool CanUtilize => InitSucceeded && SpaceResult >= 0;
}
