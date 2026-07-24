namespace ProcessToBurp.Logging;

/// <summary>
/// Represents a sanitized application log entry ready for asynchronous persistence.
/// </summary>
public sealed class AppLogEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppLogEntry"/> class.
    /// </summary>
    /// <param name="timestamp">The time at which the event occurred.</param>
    /// <param name="level">The event severity.</param>
    /// <param name="category">The producing component name.</param>
    /// <param name="message">A metadata-only event description.</param>
    /// <param name="exceptionText">Optional exception details.</param>
    public AppLogEntry(
        DateTimeOffset timestamp,
        AppLogLevel level,
        string category,
        string message,
        string? exceptionText)
    {
        Timestamp = timestamp;
        Level = level;
        Category = LogMessageSanitizer.SanitizeCategory(category);
        Message = LogMessageSanitizer.Sanitize(message, LogMessageSanitizer.MaximumMessageLength);
        ExceptionText = string.IsNullOrWhiteSpace(exceptionText)
            ? null
            : LogMessageSanitizer.Sanitize(exceptionText, LogMessageSanitizer.MaximumExceptionLength);
    }

    /// <summary>
    /// Gets the event time.
    /// </summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>
    /// Gets the event severity.
    /// </summary>
    public AppLogLevel Level { get; }

    /// <summary>
    /// Gets the producing component name.
    /// </summary>
    public string Category { get; }

    /// <summary>
    /// Gets the sanitized event description.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets sanitized exception details when an exception was supplied.
    /// </summary>
    public string? ExceptionText { get; }

    /// <summary>
    /// Formats the entry according to the ProcessToBurp file-log convention.
    /// </summary>
    /// <returns>A single safe line for the log file.</returns>
    public string Format()
    {
        var localTimestamp = Timestamp.LocalDateTime;
        var level = Level.ToString().ToUpperInvariant();
        var exceptionSuffix = ExceptionText is null ? string.Empty : $" | Exception: {ExceptionText}";
        return $"{localTimestamp:yyyy-MM-dd HH:mm:ss.fff} [{level}] [{Category}] {Message}{exceptionSuffix}";
    }
}
