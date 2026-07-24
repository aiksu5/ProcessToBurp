using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the TUN subset returned by Mihomo's active configuration API.
/// </summary>
public sealed class MihomoTunConfigInfo
{
    /// <summary>
    /// Gets or sets a value indicating whether TUN is currently enabled.
    /// </summary>
    [JsonPropertyName("enable")]
    public bool Enable { get; set; }
}
