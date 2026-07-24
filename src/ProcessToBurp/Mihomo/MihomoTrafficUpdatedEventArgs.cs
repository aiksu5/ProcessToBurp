namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides a throttled Mihomo traffic update ready for marshaling to the UI thread.
/// </summary>
public sealed class MihomoTrafficUpdatedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoTrafficUpdatedEventArgs"/> class.
    /// </summary>
    /// <param name="receivedAt">The time the update was accepted by the monitor.</param>
    /// <param name="uploadBytesPerSecond">The current upload rate in bytes per second.</param>
    /// <param name="downloadBytesPerSecond">The current download rate in bytes per second.</param>
    /// <param name="uploadTotalBytes">The cumulative uploaded bytes.</param>
    /// <param name="downloadTotalBytes">The cumulative downloaded bytes.</param>
    public MihomoTrafficUpdatedEventArgs(
        DateTimeOffset receivedAt,
        long uploadBytesPerSecond,
        long downloadBytesPerSecond,
        long uploadTotalBytes,
        long downloadTotalBytes)
    {
        ReceivedAt = receivedAt;
        UploadBytesPerSecond = uploadBytesPerSecond;
        DownloadBytesPerSecond = downloadBytesPerSecond;
        UploadTotalBytes = uploadTotalBytes;
        DownloadTotalBytes = downloadTotalBytes;
    }

    /// <summary>
    /// Gets the time the monitor accepted this update.
    /// </summary>
    public DateTimeOffset ReceivedAt { get; }

    /// <summary>
    /// Gets the current upload rate in bytes per second.
    /// </summary>
    public long UploadBytesPerSecond { get; }

    /// <summary>
    /// Gets the current download rate in bytes per second.
    /// </summary>
    public long DownloadBytesPerSecond { get; }

    /// <summary>
    /// Gets cumulative uploaded bytes.
    /// </summary>
    public long UploadTotalBytes { get; }

    /// <summary>
    /// Gets cumulative downloaded bytes.
    /// </summary>
    public long DownloadTotalBytes { get; }
}
