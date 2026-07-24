namespace ProcessToBurp.Logging;

/// <summary>
/// Receives already-sanitized structured Mihomo log fields without blocking monitor callbacks.
/// </summary>
public interface IMihomoLogSink
{
    /// <summary>
    /// Queues a structured Mihomo log entry for durable diagnostics.
    /// </summary>
    /// <param name="sourceTime">The timestamp supplied by Mihomo.</param>
    /// <param name="level">The Mihomo log level.</param>
    /// <param name="message">The sanitized log message.</param>
    void TryWrite(string sourceTime, string level, string message);
}
