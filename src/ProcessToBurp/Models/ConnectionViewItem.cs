namespace ProcessToBurp.Models;

/// <summary>
/// Represents one active connection formatted for ProcessToBurp's connection list.
/// </summary>
public sealed class ConnectionViewItem
{
    /// <summary>
    /// Gets the Mihomo connection identifier used for individual close operations.
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Gets the connection start time.
    /// </summary>
    public DateTimeOffset StartTime { get; init; }

    /// <summary>
    /// Gets the identified process name.
    /// </summary>
    public string ProcessName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the identified process executable path.
    /// </summary>
    public string ProcessPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the transport protocol.
    /// </summary>
    public string Network { get; init; } = string.Empty;

    /// <summary>
    /// Gets the source address and port.
    /// </summary>
    public string Source { get; init; } = string.Empty;

    /// <summary>
    /// Gets the destination host or address and port.
    /// </summary>
    public string Destination { get; init; } = string.Empty;

    /// <summary>
    /// Gets the matched Mihomo rule.
    /// </summary>
    public string Rule { get; init; } = string.Empty;

    /// <summary>
    /// Gets the selected proxy chain.
    /// </summary>
    public string ProxyChain { get; init; } = string.Empty;

    /// <summary>
    /// Gets the bytes uploaded on this connection.
    /// </summary>
    public long UploadBytes { get; init; }

    /// <summary>
    /// Gets the bytes downloaded on this connection.
    /// </summary>
    public long DownloadBytes { get; init; }
}
