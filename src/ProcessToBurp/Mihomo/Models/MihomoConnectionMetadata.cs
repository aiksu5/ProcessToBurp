using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the connection metadata Mihomo provides for an active flow.
/// </summary>
public sealed class MihomoConnectionMetadata
{
    /// <summary>
    /// Gets or sets the transport network, such as TCP or UDP.
    /// </summary>
    [JsonPropertyName("network")]
    public string Network { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source IP address.
    /// </summary>
    [JsonPropertyName("sourceIP")]
    public string SourceIp { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source TCP or UDP port.
    /// </summary>
    [JsonPropertyName("sourcePort")]
    public string SourcePort { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the destination IP address.
    /// </summary>
    [JsonPropertyName("destinationIP")]
    public string DestinationIp { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the destination TCP or UDP port.
    /// </summary>
    [JsonPropertyName("destinationPort")]
    public string DestinationPort { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the sniffed destination host when available.
    /// </summary>
    [JsonPropertyName("host")]
    public string Host { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Windows process name when Mihomo identified it.
    /// </summary>
    [JsonPropertyName("process")]
    public string Process { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Windows executable path when Mihomo identified it.
    /// </summary>
    [JsonPropertyName("processPath")]
    public string ProcessPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the remote destination string supplied by Mihomo when available.
    /// </summary>
    [JsonPropertyName("remoteDestination")]
    public string RemoteDestination { get; set; } = string.Empty;
}
