using System.Text.Json.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the configuration fields used to verify that Mihomo applied the generated runtime configuration.
/// </summary>
public sealed class MihomoConfigsInfo
{
    /// <summary>
    /// Gets or sets the active TUN configuration when Mihomo returned it.
    /// </summary>
    [JsonPropertyName("tun")]
    public MihomoTunConfigInfo? Tun { get; set; }
}
