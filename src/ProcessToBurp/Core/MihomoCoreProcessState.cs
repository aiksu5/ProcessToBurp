namespace ProcessToBurp.Core;

/// <summary>
/// Identifies one Mihomo process started and owned by ProcessToBurp without retaining its API secret.
/// </summary>
public sealed class MihomoCoreProcessState
{
    /// <summary>
    /// Gets or sets the Windows process identifier of the managed Mihomo child.
    /// </summary>
    public int ProcessId { get; set; }

    /// <summary>
    /// Gets or sets the UTC time at which the managed process was observed as started.
    /// </summary>
    public DateTimeOffset StartedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets the canonical executable path validated before launch.
    /// </summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SHA-256 of the executable validated before launch.
    /// </summary>
    public string ExecutableSha256 { get; set; } = string.Empty;
}
