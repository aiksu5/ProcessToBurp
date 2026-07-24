using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides a throttled connections snapshot ready for marshaling to the UI thread.
/// </summary>
public sealed class MihomoConnectionsUpdatedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoConnectionsUpdatedEventArgs"/> class.
    /// </summary>
    /// <param name="receivedAt">The time the snapshot was accepted by the monitor.</param>
    /// <param name="uploadTotal">The cumulative upload total in bytes.</param>
    /// <param name="downloadTotal">The cumulative download total in bytes.</param>
    /// <param name="memoryBytes">The Mihomo memory usage in bytes.</param>
    /// <param name="connections">The UI-ready active connections.</param>
    public MihomoConnectionsUpdatedEventArgs(
        DateTimeOffset receivedAt,
        long uploadTotal,
        long downloadTotal,
        long memoryBytes,
        IEnumerable<ConnectionViewItem> connections)
    {
        ArgumentNullException.ThrowIfNull(connections);

        ReceivedAt = receivedAt;
        UploadTotal = uploadTotal;
        DownloadTotal = downloadTotal;
        MemoryBytes = memoryBytes;
        Connections = connections.ToArray();
    }

    /// <summary>
    /// Gets the time the monitor accepted this snapshot.
    /// </summary>
    public DateTimeOffset ReceivedAt { get; }

    /// <summary>
    /// Gets cumulative uploaded bytes.
    /// </summary>
    public long UploadTotal { get; }

    /// <summary>
    /// Gets cumulative downloaded bytes.
    /// </summary>
    public long DownloadTotal { get; }

    /// <summary>
    /// Gets Mihomo memory usage in bytes.
    /// </summary>
    public long MemoryBytes { get; }

    /// <summary>
    /// Gets the active connections ready for the UI.
    /// </summary>
    public IReadOnlyList<ConnectionViewItem> Connections { get; }
}
