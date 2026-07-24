namespace ProcessToBurp.Logging;

/// <summary>
/// Writes safe application diagnostics without blocking UI or network-monitoring work.
/// </summary>
public interface IAppLogger
{
    /// <summary>
    /// Queues a log entry at the supplied severity.
    /// </summary>
    /// <param name="level">The event severity.</param>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    /// <param name="exception">An optional exception whose details are sanitized before persistence.</param>
    void Log(AppLogLevel level, string category, string message, Exception? exception = null);

    /// <summary>
    /// Queues an informational event.
    /// </summary>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    void Information(string category, string message);

    /// <summary>
    /// Queues a warning event.
    /// </summary>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    void Warning(string category, string message);

    /// <summary>
    /// Queues an error event.
    /// </summary>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    /// <param name="exception">The exception associated with the failed operation.</param>
    void Error(string category, string message, Exception? exception = null);

    /// <summary>
    /// Queues a critical event.
    /// </summary>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    /// <param name="exception">The exception associated with the critical failure.</param>
    void Critical(string category, string message, Exception? exception = null);
}
