namespace ProcessToBurp.Mihomo;

/// <summary>
/// Monitors structured Mihomo logs without directly mutating UI controls.
/// </summary>
public interface ILogMonitor
{
    /// <summary>
    /// Occurs at most once per second with a batch of sanitized log entries.
    /// </summary>
    event EventHandler<MihomoLogsUpdatedEventArgs>? Updated;

    /// <summary>
    /// Runs the structured logs WebSocket channel until cancellation or a non-recoverable channel failure.
    /// </summary>
    /// <param name="minimumLevel">The Mihomo log level requested from the endpoint.</param>
    /// <param name="canReconnect">Returns whether the owning core still runs and reconnection remains appropriate.</param>
    /// <param name="cancellationToken">A token that ends monitoring.</param>
    /// <returns>A task that completes after the monitor stops.</returns>
    Task RunAsync(string minimumLevel, Func<bool> canReconnect, CancellationToken cancellationToken);
}
