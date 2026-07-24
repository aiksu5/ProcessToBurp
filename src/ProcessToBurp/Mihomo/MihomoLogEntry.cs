namespace ProcessToBurp.Mihomo;

/// <summary>
/// Represents one sanitized Mihomo log entry ready for display or application-log persistence.
/// </summary>
public sealed class MihomoLogEntry
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoLogEntry"/> class.
    /// </summary>
    /// <param name="time">The time Mihomo assigned to the entry.</param>
    /// <param name="level">The log level returned by Mihomo.</param>
    /// <param name="message">The sanitized log message.</param>
    public MihomoLogEntry(string time, string level, string message)
    {
        Time = time ?? string.Empty;
        Level = level ?? string.Empty;
        Message = message ?? string.Empty;
    }

    /// <summary>
    /// Gets the time Mihomo assigned to the entry.
    /// </summary>
    public string Time { get; }

    /// <summary>
    /// Gets the log level returned by Mihomo.
    /// </summary>
    public string Level { get; }

    /// <summary>
    /// Gets the sanitized log message.
    /// </summary>
    public string Message { get; }
}
