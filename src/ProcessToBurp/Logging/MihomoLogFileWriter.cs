using System.Diagnostics;
using System.Text;
using System.Threading.Channels;
using ProcessToBurp.Core;

namespace ProcessToBurp.Logging;

/// <summary>
/// Asynchronously persists sanitized structured Mihomo logs with bounded daily-file retention.
/// </summary>
public sealed class MihomoLogFileWriter : IMihomoLogSink, IAsyncDisposable
{
    private const long MaximumFileSizeBytes = 20L * 1024 * 1024;
    private const int MaximumRetainedFiles = 10;
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths _appPaths;
    private readonly Channel<MihomoLogRecord> _channel;
    private readonly Task _writerTask;
    private int _disposed;

    /// <summary>
    /// Initializes a durable sink for Mihomo's structured log stream.
    /// </summary>
    /// <param name="appPaths">The per-user log locations used for daily Mihomo diagnostics.</param>
    public MihomoLogFileWriter(AppPaths appPaths)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _channel = Channel.CreateUnbounded<MihomoLogRecord>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
        _writerTask = Task.Run(ProcessQueueAsync);
    }

    /// <inheritdoc />
    public void TryWrite(string sourceTime, string level, string message)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var record = new MihomoLogRecord(
            DateTimeOffset.Now,
            LogMessageSanitizer.Sanitize(sourceTime, maximumLength: 128),
            LogMessageSanitizer.Sanitize(level, maximumLength: 32),
            LogMessageSanitizer.Sanitize(message, LogMessageSanitizer.MaximumMessageLength));
        _channel.Writer.TryWrite(record);
    }

    /// <inheritdoc />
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
            await foreach (var record in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try
                {
                    await AppendRecordAsync(record).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    Debug.WriteLine($"ProcessToBurp Mihomo log write failed: {exception.Message}");
                }
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"ProcessToBurp Mihomo log worker stopped unexpectedly: {exception.Message}");
        }
    }

    private async Task AppendRecordAsync(MihomoLogRecord record)
    {
        _appPaths.EnsureDirectories();
        var line = $"{record.ReceivedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss.fff} [{record.Level.ToUpperInvariant()}] [Mihomo] {record.Message}";
        if (!string.IsNullOrWhiteSpace(record.SourceTime))
        {
            line += $" | SourceTime={record.SourceTime}";
        }

        var payload = Utf8WithoutBom.GetBytes(line + Environment.NewLine);
        var logPath = SelectLogFilePath(DateOnly.FromDateTime(record.ReceivedAt.LocalDateTime), payload.Length);
        await using var stream = new FileStream(
            logPath,
            FileMode.Append,
            FileAccess.Write,
            FileShare.Read,
            bufferSize: 16 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await stream.WriteAsync(payload).ConfigureAwait(false);
        await stream.FlushAsync().ConfigureAwait(false);
        PruneOldLogFiles();
    }

    private string SelectLogFilePath(DateOnly date, int entrySizeBytes)
    {
        for (var sequence = 0; ; sequence++)
        {
            var candidatePath = sequence == 0
                ? _appPaths.GetMihomoLogFilePath(date)
                : Path.Combine(_appPaths.LogsDirectory, $"mihomo-{date:yyyy-MM-dd}.{sequence}.log");
            if (!File.Exists(candidatePath) || new FileInfo(candidatePath).Length + entrySizeBytes <= MaximumFileSizeBytes)
            {
                return candidatePath;
            }
        }
    }

    private void PruneOldLogFiles()
    {
        var filesToDelete = Directory
            .EnumerateFiles(_appPaths.LogsDirectory, "mihomo-*.log", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Skip(MaximumRetainedFiles)
            .ToArray();

        foreach (var file in filesToDelete)
        {
            try
            {
                file.Delete();
            }
            catch (IOException exception)
            {
                Debug.WriteLine($"ProcessToBurp Mihomo log retention failed: {exception.Message}");
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.WriteLine($"ProcessToBurp Mihomo log retention failed: {exception.Message}");
            }
        }
    }

    private sealed class MihomoLogRecord
    {
        public MihomoLogRecord(DateTimeOffset receivedAt, string sourceTime, string level, string message)
        {
            ReceivedAt = receivedAt;
            SourceTime = sourceTime;
            Level = level;
            Message = message;
        }

        public DateTimeOffset ReceivedAt { get; }

        public string SourceTime { get; }

        public string Level { get; }

        public string Message { get; }
    }
}
