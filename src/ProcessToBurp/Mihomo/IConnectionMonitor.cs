namespace ProcessToBurp.Mihomo;

/// <summary>
/// Monitors Mihomo connection snapshots without directly mutating UI controls.
/// </summary>
public interface IConnectionMonitor
{
    /// <summary>
    /// Occurs at most once per second with UI-ready active connection data.
    /// </summary>
    event EventHandler<MihomoConnectionsUpdatedEventArgs>? Updated;

    /// <summary>
    /// Runs the connection WebSocket channel until cancellation or a non-recoverable channel failure.
    /// </summary>
    /// <param name="canReconnect">Returns whether the owning core still runs and reconnection remains appropriate.</param>
    /// <param name="cancellationToken">A token that ends monitoring.</param>
    /// <returns>A task that completes after the monitor stops.</returns>
    Task RunAsync(Func<bool> canReconnect, CancellationToken cancellationToken);
}
