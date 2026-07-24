using ProcessToBurp.Core;

namespace ProcessToBurp.Logging;

/// <summary>
/// Queues sanitized diagnostic events for non-blocking application logging.
/// </summary>
public sealed class AppLogger : IAppLogger, IAsyncDisposable
{
    private readonly FileLogWriter _fileLogWriter;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppLogger"/> class.
    /// </summary>
    /// <param name="appPaths">The application paths used to locate the log directory.</param>
    public AppLogger(AppPaths appPaths)
    {
        _fileLogWriter = new FileLogWriter(appPaths ?? throw new ArgumentNullException(nameof(appPaths)));
    }

    /// <inheritdoc />
    public void Log(AppLogLevel level, string category, string message, Exception? exception = null)
    {
        var entry = new AppLogEntry(
            DateTimeOffset.Now,
            level,
            category,
            message,
            exception?.ToString());

        _fileLogWriter.TryWrite(entry);
    }

    /// <inheritdoc />
    public void Information(string category, string message)
    {
        Log(AppLogLevel.Information, category, message);
    }

    /// <inheritdoc />
    public void Warning(string category, string message)
    {
        Log(AppLogLevel.Warning, category, message);
    }

    /// <inheritdoc />
    public void Error(string category, string message, Exception? exception = null)
    {
        Log(AppLogLevel.Error, category, message, exception);
    }

    /// <inheritdoc />
    public void Critical(string category, string message, Exception? exception = null)
    {
        Log(AppLogLevel.Critical, category, message, exception);
    }

    /// <summary>
    /// Flushes queued entries and releases the background log writer.
    /// </summary>
    /// <returns>A task that completes once queued entries have been handled.</returns>
    public ValueTask DisposeAsync()
    {
        return _fileLogWriter.DisposeAsync();
    }
}
