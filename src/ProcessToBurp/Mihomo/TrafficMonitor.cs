using System.Text.Json;
using System.Text.Json.Serialization;
using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Converts Mihomo traffic messages into throttled UI-ready traffic updates.
/// </summary>
public sealed class TrafficMonitor : ITrafficMonitor
{
    private static readonly TimeSpan MinimumUpdateInterval = TimeSpan.FromSeconds(1);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private readonly IMihomoWebSocketClient _webSocketClient;
    private readonly object _updateLock = new();
    private DateTimeOffset _lastPublishedAt = DateTimeOffset.MinValue;
    private int _running;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrafficMonitor"/> class.
    /// </summary>
    /// <param name="webSocketClient">The independent WebSocket client used for the traffic channel.</param>
    public TrafficMonitor(IMihomoWebSocketClient webSocketClient)
    {
        _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
    }

    /// <inheritdoc />
    public event EventHandler<MihomoTrafficUpdatedEventArgs>? Updated;

    /// <inheritdoc />
    public async Task RunAsync(Func<bool> canReconnect, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canReconnect);

        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            throw new InvalidOperationException("The Mihomo traffic monitor is already running.");
        }

        try
        {
            await _webSocketClient.ReceiveAsync(
                "traffic",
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

        var traffic = JsonSerializer.Deserialize<MihomoTrafficInfo>(message, SerializerOptions)
            ?? throw new JsonException("The Mihomo traffic update was empty.");
        var now = DateTimeOffset.UtcNow;

        lock (_updateLock)
        {
            if (now - _lastPublishedAt < MinimumUpdateInterval)
            {
                return Task.CompletedTask;
            }

            _lastPublishedAt = now;
        }

        Updated?.Invoke(this, new MihomoTrafficUpdatedEventArgs(
            now,
            traffic.UploadBytesPerSecond,
            traffic.DownloadBytesPerSecond,
            traffic.UploadTotalBytes,
            traffic.DownloadTotalBytes));
        return Task.CompletedTask;
    }
}
