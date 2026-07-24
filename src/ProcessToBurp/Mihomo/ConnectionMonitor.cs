using System.Text.Json;
using System.Text.Json.Serialization;
using ProcessToBurp.Mihomo.Models;
using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Converts Mihomo connection snapshots into throttled UI-ready connection rows.
/// </summary>
public sealed class ConnectionMonitor : IConnectionMonitor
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
    /// Initializes a new instance of the <see cref="ConnectionMonitor"/> class.
    /// </summary>
    /// <param name="webSocketClient">The independent WebSocket client used for the connections channel.</param>
    public ConnectionMonitor(IMihomoWebSocketClient webSocketClient)
    {
        _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
    }

    /// <inheritdoc />
    public event EventHandler<MihomoConnectionsUpdatedEventArgs>? Updated;

    /// <inheritdoc />
    public async Task RunAsync(Func<bool> canReconnect, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canReconnect);

        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            throw new InvalidOperationException("The Mihomo connection monitor is already running.");
        }

        try
        {
            await _webSocketClient.ReceiveAsync(
                "connections?interval=1000",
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

        var snapshot = JsonSerializer.Deserialize<MihomoConnectionsSnapshot>(message, SerializerOptions);
        if (snapshot is null)
        {
            throw new JsonException("The Mihomo connections snapshot was empty.");
        }

        var now = DateTimeOffset.UtcNow;
        lock (_updateLock)
        {
            if (now - _lastPublishedAt < MinimumUpdateInterval)
            {
                return Task.CompletedTask;
            }

            _lastPublishedAt = now;
        }

        var connections = (snapshot.Connections ?? [])
            .Select(ToConnectionViewItem)
            .ToArray();
        Updated?.Invoke(this, new MihomoConnectionsUpdatedEventArgs(
            now,
            snapshot.UploadTotal,
            snapshot.DownloadTotal,
            snapshot.Memory,
            connections));
        return Task.CompletedTask;
    }

    private static ConnectionViewItem ToConnectionViewItem(MihomoConnectionInfo connection)
    {
        var metadata = connection.Metadata ?? new MihomoConnectionMetadata();
        var chain = connection.Chains is { Count: > 0 }
            ? connection.Chains
            : connection.ProviderChains ?? [];

        return new ConnectionViewItem
        {
            Id = connection.Id,
            StartTime = connection.Start,
            ProcessName = metadata.Process,
            ProcessPath = metadata.ProcessPath,
            Network = metadata.Network,
            Source = FormatAddress(metadata.SourceIp, metadata.SourcePort),
            Destination = FormatDestination(metadata),
            Rule = FormatRule(connection.Rule, connection.RulePayload),
            ProxyChain = string.Join(" → ", chain),
            UploadBytes = connection.Upload,
            DownloadBytes = connection.Download
        };
    }

    private static string FormatDestination(MihomoConnectionMetadata metadata)
    {
        var destination = !string.IsNullOrWhiteSpace(metadata.Host)
            ? metadata.Host
            : !string.IsNullOrWhiteSpace(metadata.RemoteDestination)
                ? metadata.RemoteDestination
                : metadata.DestinationIp;

        if (string.IsNullOrWhiteSpace(metadata.DestinationPort) || destination.Contains(':'))
        {
            return destination;
        }

        return $"{destination}:{metadata.DestinationPort}";
    }

    private static string FormatAddress(string address, string port)
    {
        if (string.IsNullOrWhiteSpace(port) || address.Contains(':'))
        {
            return address;
        }

        return $"{address}:{port}";
    }

    private static string FormatRule(string rule, string payload)
    {
        if (string.IsNullOrWhiteSpace(rule))
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(payload) ? rule : $"{rule},{payload}";
    }
}
