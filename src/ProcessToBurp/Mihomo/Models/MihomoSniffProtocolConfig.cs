using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents ports and destination handling for a sniffed protocol.
/// </summary>
public sealed class MihomoSniffProtocolConfig
{
    /// <summary>
    /// Gets or sets port or port-range expressions to sniff.
    /// </summary>
    [YamlMember(Alias = "ports")]
    public List<string> Ports { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether this protocol replaces the destination with the sniffed host.
    /// </summary>
    [YamlMember(Alias = "override-destination")]
    public bool OverrideDestination { get; set; } = true;
}
