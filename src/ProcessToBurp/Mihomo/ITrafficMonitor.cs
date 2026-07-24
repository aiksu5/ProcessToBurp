namespace ProcessToBurp.Mihomo;

/// <summary>
/// Monitors Mihomo traffic without directly mutating UI controls.
/// </summary>
public interface ITrafficMonitor
{
    /// <summary>
    /// Occurs at most once per second with the latest rate and cumulative traffic values.
    /// </summary>
    event EventHandler<MihomoTrafficUpdatedEventArgs>? Updated;

    /// <summary>
    /// Runs the traffic WebSocket channel until cancellation or a non-recoverable channel failure.
    /// </summary>
    /// <param name="canReconnect">Returns whether the owning core still runs and reconnection remains appropriate.</param>
    /// <param name="cancellationToken">A token that ends monitoring.</param>
    /// <returns>A task that completes after the monitor stops.</returns>
    Task RunAsync(Func<bool> canReconnect, CancellationToken cancellationToken);
}
