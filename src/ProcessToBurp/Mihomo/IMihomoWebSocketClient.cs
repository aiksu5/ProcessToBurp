namespace ProcessToBurp.Mihomo;

/// <summary>
/// Receives authenticated messages from a local Mihomo WebSocket endpoint.
/// </summary>
public interface IMihomoWebSocketClient
{
    /// <summary>
    /// Connects to one Mihomo WebSocket channel and dispatches each complete text message.
    /// </summary>
    /// <param name="relativePathAndQuery">The endpoint path and optional query string, such as <c>logs?level=info</c>.</param>
    /// <param name="onMessageAsync">The asynchronous receiver for each complete text message.</param>
    /// <param name="canReconnect">Returns whether the owning core is still running and reconnects remain appropriate.</param>
    /// <param name="cancellationToken">A token that ends connection, delay, and receive operations.</param>
    /// <returns>A task that completes when the socket closes after reconnection is no longer allowed.</returns>
    Task ReceiveAsync(
        string relativePathAndQuery,
        Func<string, CancellationToken, Task> onMessageAsync,
        Func<bool> canReconnect,
        CancellationToken cancellationToken);
}
