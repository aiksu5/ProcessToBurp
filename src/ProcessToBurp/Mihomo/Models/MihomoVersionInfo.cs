using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the version information returned by Mihomo's local controller API.
/// </summary>
public sealed class MihomoVersionInfo
{
    /// <summary>
    /// Gets or sets the core version string.
    /// </summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether this is a Meta/Mihomo core API.
    /// </summary>
    [JsonPropertyName("meta")]
    public bool Meta { get; set; }
}
