using System.Text.Json;
using System.Text.Json.Serialization;
using ProcessToBurp.Logging;
using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Converts Mihomo structured logs into bounded, sanitized UI-ready batches.
/// </summary>
public sealed class LogMonitor : ILogMonitor
{
    private static readonly TimeSpan MinimumUpdateInterval = TimeSpan.FromSeconds(1);
    private static readonly HashSet<string> SupportedLevels = new(StringComparer.OrdinalIgnoreCase)
    {
        "debug",
        "info",
        "warning",
        "error"
    };
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private readonly IMihomoWebSocketClient _webSocketClient;
    private readonly IMihomoLogSink? _logSink;
    private readonly object _updateLock = new();
    private readonly List<MihomoLogEntry> _pendingEntries = [];
    private DateTimeOffset _lastPublishedAt = DateTimeOffset.MinValue;
    private int _running;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogMonitor"/> class.
    /// </summary>
    /// <param name="webSocketClient">The independent WebSocket client used for the structured logs channel.</param>
    /// <param name="logSink">An optional asynchronous durable sink for sanitized structured entries.</param>
    public LogMonitor(IMihomoWebSocketClient webSocketClient, IMihomoLogSink? logSink = null)
    {
        _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
        _logSink = logSink;
    }

    /// <inheritdoc />
    public event EventHandler<MihomoLogsUpdatedEventArgs>? Updated;

    /// <inheritdoc />
    public async Task RunAsync(string minimumLevel, Func<bool> canReconnect, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(minimumLevel);
        ArgumentNullException.ThrowIfNull(canReconnect);

        var normalizedLevel = minimumLevel.Trim().ToLowerInvariant();
        if (!SupportedLevels.Contains(normalizedLevel))
        {
            throw new ArgumentException("Mihomo logs support debug, info, warning, or error levels.", nameof(minimumLevel));
        }

        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            throw new InvalidOperationException("The Mihomo log monitor is already running.");
        }

        try
        {
            await _webSocketClient.ReceiveAsync(
                $"logs?level={Uri.EscapeDataString(normalizedLevel)}&format=structured",
                HandleMessageAsync,
                canReconnect,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    private Task HandleMessageAsync(string message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var structuredLog = JsonSerializer.Deserialize<MihomoStructuredLogMessage>(message, SerializerOptions)
            ?? throw new JsonException("The Mihomo structured log message was empty.");
        var entry = new MihomoLogEntry(
            structuredLog.Time,
            structuredLog.Level,
            LogMessageSanitizer.Sanitize(structuredLog.Message, LogMessageSanitizer.MaximumMessageLength));
        _logSink?.TryWrite(entry.Time, entry.Level, entry.Message);
        var now = DateTimeOffset.UtcNow;
        MihomoLogEntry[]? batch = null;

        lock (_updateLock)
        {
            _pendingEntries.Add(entry);
            if (_pendingEntries.Count > 500)
            {
                _pendingEntries.RemoveRange(0, _pendingEntries.Count - 500);
            }

            if (now - _lastPublishedAt >= MinimumUpdateInterval)
            {
                _lastPublishedAt = now;
                batch = _pendingEntries.ToArray();
                _pendingEntries.Clear();
            }
        }

        if (batch is not null)
        {
            Updated?.Invoke(this, new MihomoLogsUpdatedEventArgs(now, batch));
        }

        return Task.CompletedTask;
    }
}
