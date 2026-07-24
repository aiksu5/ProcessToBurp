namespace ProcessToBurp.Core;

/// <summary>
/// Stores non-secret diagnostics for the active ProcessToBurp Mihomo session.
/// </summary>
public sealed class MihomoRuntimeContext
{
    /// <summary>
    /// Gets or sets the PID of the managed Mihomo process.
    /// </summary>
    public int ProcessId { get; set; }

    /// <summary>
    /// Gets or sets the loopback controller port selected for this session.
    /// </summary>
    public int ControllerPort { get; set; }

    /// <summary>
    /// Gets or sets the verified Mihomo version from the immutable core manifest.
    /// </summary>
    public string CoreVersion { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC time at which this session was initialized.
    /// </summary>
    public DateTimeOffset StartedAtUtc { get; set; }
}
