using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents HTTP and TLS port settings beneath the Mihomo sniffer section.
/// </summary>
public sealed class MihomoSniffConfig
{
    /// <summary>
    /// Gets or sets HTTP sniffing ports and behavior.
    /// </summary>
    [YamlMember(Alias = "HTTP")]
    public MihomoSniffProtocolConfig Http { get; set; } = new();

    /// <summary>
    /// Gets or sets TLS sniffing ports and behavior.
    /// </summary>
    [YamlMember(Alias = "TLS")]
    public MihomoSniffProtocolConfig Tls { get; set; } = new();
}
