using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents traffic rates and cumulative byte totals returned by Mihomo.
/// </summary>
public sealed class MihomoTrafficInfo
{
    /// <summary>
    /// Gets or sets the current upload rate in bytes per second.
    /// </summary>
    [JsonPropertyName("up")]
    public long UploadBytesPerSecond { get; set; }

    /// <summary>
    /// Gets or sets the current download rate in bytes per second.
    /// </summary>
    [JsonPropertyName("down")]
    public long DownloadBytesPerSecond { get; set; }

    /// <summary>
    /// Gets or sets cumulative uploaded bytes.
    /// </summary>
    [JsonPropertyName("upTotal")]
    public long UploadTotalBytes { get; set; }

    /// <summary>
    /// Gets or sets cumulative downloaded bytes.
    /// </summary>
    [JsonPropertyName("downTotal")]
    public long DownloadTotalBytes { get; set; }
}
