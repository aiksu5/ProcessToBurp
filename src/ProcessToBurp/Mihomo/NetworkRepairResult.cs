namespace ProcessToBurp.Mihomo;

/// <summary>
/// Describes the bounded actions and non-fatal warnings from a conservative network repair attempt.
/// </summary>
public sealed class NetworkRepairResult
{
    /// <summary>
    /// Initializes a repair result.
    /// </summary>
    /// <param name="recordedCoreTerminated">Whether a recorded and identity-verified residual core was terminated.</param>
    /// <param name="shutdownConfigurationConfirmed">Whether the temporary TUN-disabled recovery core confirmed its configuration.</param>
    /// <param name="dnsFlushed">Whether the user-requested DNS cache flush completed successfully.</param>
    /// <param name="warnings">Non-fatal warnings encountered during repair.</param>
    public NetworkRepairResult(
        bool recordedCoreTerminated,
        bool shutdownConfigurationConfirmed,
        bool dnsFlushed,
        IEnumerable<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);

        RecordedCoreTerminated = recordedCoreTerminated;
        ShutdownConfigurationConfirmed = shutdownConfigurationConfirmed;
        DnsFlushed = dnsFlushed;
        Warnings = warnings.ToArray();
    }

    /// <summary>
    /// Gets whether a residual process matched the protected PID record and was terminated.
    /// </summary>
    public bool RecordedCoreTerminated { get; }

    /// <summary>
    /// Gets whether a temporary recovery core confirmed <c>tun.enable=false</c> through its local API.
    /// </summary>
    public bool ShutdownConfigurationConfirmed { get; }

    /// <summary>
    /// Gets whether an explicitly requested DNS cache flush succeeded.
    /// </summary>
    public bool DnsFlushed { get; }

    /// <summary>
    /// Gets non-fatal, user-safe warnings.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }
}
