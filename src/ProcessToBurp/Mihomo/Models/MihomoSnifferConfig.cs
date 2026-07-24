using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents Mihomo protocol sniffing settings.
/// </summary>
public sealed class MihomoSnifferConfig
{
    /// <summary>
    /// Gets or sets a value indicating whether traffic sniffing is enabled.
    /// </summary>
    [YamlMember(Alias = "enable")]
    public bool Enable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether DNS mappings are forced for sniffed connections.
    /// </summary>
    [YamlMember(Alias = "force-dns-mapping")]
    public bool ForceDnsMapping { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether pure IP destinations are parsed.
    /// </summary>
    [YamlMember(Alias = "parse-pure-ip")]
    public bool ParsePureIp { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether sniffed destinations replace the original destination globally.
    /// </summary>
    [YamlMember(Alias = "override-destination")]
    public bool OverrideDestination { get; set; }

    /// <summary>
    /// Gets or sets protocol-specific sniffing settings.
    /// </summary>
    [YamlMember(Alias = "sniff")]
    public MihomoSniffConfig Sniff { get; set; } = new();
}
