namespace ProcessToBurp.Mihomo;

/// <summary>
/// Indicates that a Mihomo WebSocket channel disconnected more times than its bounded retry policy permits.
/// </summary>
public sealed class MihomoWebSocketDisconnectedException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoWebSocketDisconnectedException"/> class.
    /// </summary>
    /// <param name="endpoint">The local endpoint that could not remain connected.</param>
    /// <param name="innerException">The most recent connection failure when one was available.</param>
    public MihomoWebSocketDisconnectedException(Uri endpoint, Exception? innerException)
        : base($"Mihomo WebSocket disconnected repeatedly: {endpoint.AbsolutePath}", innerException)
    {
        Endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
    }

    /// <summary>
    /// Gets the local endpoint that exhausted reconnection attempts.
    /// </summary>
    public Uri Endpoint { get; }
}
