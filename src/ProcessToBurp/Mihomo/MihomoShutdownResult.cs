namespace ProcessToBurp.Mihomo;

/// <summary>
/// Describes the outcome of a safe Mihomo shutdown attempt.
/// </summary>
public sealed class MihomoShutdownResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoShutdownResult"/> class.
    /// </summary>
    /// <param name="tunDisabledConfirmed">Whether the controller confirmed TUN was disabled before process termination.</param>
    /// <param name="coreStopped">Whether no managed Mihomo process remained after shutdown.</param>
    /// <param name="warnings">Non-fatal warnings encountered while attempting safe shutdown.</param>
    public MihomoShutdownResult(bool tunDisabledConfirmed, bool coreStopped, IEnumerable<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);

        TunDisabledConfirmed = tunDisabledConfirmed;
        CoreStopped = coreStopped;
        Warnings = warnings.ToArray();
    }

    /// <summary>
    /// Gets a value indicating whether Mihomo confirmed TUN was disabled before core termination.
    /// </summary>
    public bool TunDisabledConfirmed { get; }

    /// <summary>
    /// Gets a value indicating whether no managed Mihomo process remained after shutdown.
    /// </summary>
    public bool CoreStopped { get; }

    /// <summary>
    /// Gets non-fatal warnings encountered during shutdown.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }
}
