namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides a bounded batch of sanitized Mihomo log entries ready for marshaling to the UI thread.
/// </summary>
public sealed class MihomoLogsUpdatedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoLogsUpdatedEventArgs"/> class.
    /// </summary>
    /// <param name="receivedAt">The time the monitor published the batch.</param>
    /// <param name="entries">The sanitized log entries.</param>
    public MihomoLogsUpdatedEventArgs(DateTimeOffset receivedAt, IEnumerable<MihomoLogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        ReceivedAt = receivedAt;
        Entries = entries.ToArray();
    }

    /// <summary>
    /// Gets the time the monitor published this batch.
    /// </summary>
    public DateTimeOffset ReceivedAt { get; }

    /// <summary>
    /// Gets the sanitized log entries in arrival order.
    /// </summary>
    public IReadOnlyList<MihomoLogEntry> Entries { get; }
}
