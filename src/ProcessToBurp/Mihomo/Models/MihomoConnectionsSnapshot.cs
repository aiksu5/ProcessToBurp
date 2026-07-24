using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents a complete Mihomo connections snapshot delivered by HTTP or WebSocket.
/// </summary>
public sealed class MihomoConnectionsSnapshot
{
    /// <summary>
    /// Gets or sets cumulative downloaded bytes across all connections.
    /// </summary>
    [JsonPropertyName("downloadTotal")]
    public long DownloadTotal { get; set; }

    /// <summary>
    /// Gets or sets cumulative uploaded bytes across all connections.
    /// </summary>
    [JsonPropertyName("uploadTotal")]
    public long UploadTotal { get; set; }

    /// <summary>
    /// Gets or sets Mihomo memory usage in bytes.
    /// </summary>
    [JsonPropertyName("memory")]
    public long Memory { get; set; }

    /// <summary>
    /// Gets or sets the active connection list.
    /// </summary>
    [JsonPropertyName("connections")]
    public List<MihomoConnectionInfo>? Connections { get; set; } = [];
}
