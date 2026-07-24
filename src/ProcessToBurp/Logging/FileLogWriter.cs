using System.Diagnostics;
using System.Text;
using System.Threading.Channels;
using ProcessToBurp.Core;

namespace ProcessToBurp.Logging;

/// <summary>
/// Persists application log entries on a single background reader with size-based rotation and retention.
/// </summary>
public sealed class FileLogWriter : IAsyncDisposable
{
    private const long DefaultMaximumFileSizeBytes = 20L * 1024 * 1024;
    private const int DefaultMaximumRetainedFiles = 10;
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths _appPaths;
    private readonly long _maximumFileSizeBytes;
    private readonly int _maximumRetainedFiles;
    private readonly Channel<AppLogEntry> _channel;
    private readonly Task _writerTask;
    private int _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileLogWriter"/> class.
    /// </summary>
    /// <param name="appPaths">The application paths used to locate the log directory.</param>
    /// <param name="maximumFileSizeBytes">The maximum size of a single log file before rolling it.</param>
    /// <param name="maximumRetainedFiles">The maximum number of application log files to retain.</param>
    public FileLogWriter(
        AppPaths appPaths,
        long maximumFileSizeBytes = DefaultMaximumFileSizeBytes,
        int maximumRetainedFiles = DefaultMaximumRetainedFiles)
    {
        ArgumentNullException.ThrowIfNull(appPaths);

        if (maximumFileSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumFileSizeBytes));
        }

        if (maximumRetainedFiles <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumRetainedFiles));
        }

        _appPaths = appPaths;
        _maximumFileSizeBytes = maximumFileSizeBytes;
        _maximumRetainedFiles = maximumRetainedFiles;
        _channel = Channel.CreateUnbounded<AppLogEntry>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        _writerTask = Task.Run(ProcessQueueAsync);
    }

    /// <summary>
    /// Queues an entry without blocking the caller.
    /// </summary>
    /// <param name="entry">The entry to persist.</param>
    /// <returns><see langword="true"/> when the entry was queued; otherwise, <see langword="false"/>.</returns>
    public bool TryWrite(AppLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Volatile.Read(ref _disposed) == 0 && _channel.Writer.TryWrite(entry);
    }

    /// <summary>
    /// Completes the queue and waits for the background writer to handle all entries already accepted.
    /// </summary>
    /// <returns>A task that completes once the writer has stopped.</returns>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _channel.Writer.TryComplete();
        await _writerTask.ConfigureAwait(false);
    }

    private async Task ProcessQueueAsync()
    {
        try
        {
            await foreach (var entry in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try
                {
                    await AppendEntryAsync(entry).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    Debug.WriteLine($"ProcessToBurp log write failed: {exception.Message}");
                }
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"ProcessToBurp log worker stopped unexpectedly: {exception.Message}");
        }
    }

    private async Task AppendEntryAsync(AppLogEntry entry)
    {
        _appPaths.EnsureDirectories();

        var line = entry.Format() + Environment.NewLine;
        var payload = Utf8WithoutBom.GetBytes(line);
        var localDate = DateOnly.FromDateTime(entry.Timestamp.LocalDateTime);
        var logFilePath = SelectLogFilePath(localDate, payload.Length);

        await using (var stream = new FileStream(
            logFilePath,
            FileMode.Append,
            FileAccess.Write,
            FileShare.Read,
            bufferSize: 16 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            await stream.WriteAsync(payload).ConfigureAwait(false);
            await stream.FlushAsync().ConfigureAwait(false);
        }

        PruneOldLogFiles();
    }

    private string SelectLogFilePath(DateOnly date, int entrySizeBytes)
    {
        for (var sequence = 0; ; sequence++)
        {
            var candidatePath = GetLogFilePath(date, sequence);
            if (!File.Exists(candidatePath))
            {
                return candidatePath;
            }

            var currentSize = new FileInfo(candidatePath).Length;
            if (currentSize + entrySizeBytes <= _maximumFileSizeBytes)
            {
                return candidatePath;
            }
        }
    }

    private string GetLogFilePath(DateOnly date, int sequence)
    {
        return sequence == 0
            ? _appPaths.GetApplicationLogFilePath(date)
            : Path.Combine(_appPaths.LogsDirectory, $"ProcessToBurp-{date:yyyy-MM-dd}.{sequence}.log");
    }

    private void PruneOldLogFiles()
    {
        var filesToDelete = Directory
            .EnumerateFiles(_appPaths.LogsDirectory, "ProcessToBurp-*.log", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Skip(_maximumRetainedFiles)
            .ToArray();

        foreach (var file in filesToDelete)
        {
            try
            {
                file.Delete();
            }
            catch (IOException exception)
            {
                Debug.WriteLine($"ProcessToBurp log retention failed: {exception.Message}");
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.WriteLine($"ProcessToBurp log retention failed: {exception.Message}");
            }
        }
    }
}
