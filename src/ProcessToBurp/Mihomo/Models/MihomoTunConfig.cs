using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents Mihomo TUN virtual-network settings.
/// </summary>
public sealed class MihomoTunConfig
{
    /// <summary>
    /// Gets or sets a value indicating whether the TUN adapter is enabled.
    /// </summary>
    [YamlMember(Alias = "enable")]
    public bool Enable { get; set; }

    /// <summary>
    /// Gets or sets the Mihomo TUN stack implementation.
    /// </summary>
    [YamlMember(Alias = "stack")]
    public string Stack { get; set; } = "mixed";

    /// <summary>
    /// Gets or sets the virtual adapter name.
    /// </summary>
    [YamlMember(Alias = "device")]
    public string Device { get; set; } = "ProcessToBurp";

    /// <summary>
    /// Gets or sets a value indicating whether Mihomo automatically adds required routes.
    /// </summary>
    [YamlMember(Alias = "auto-route")]
    public bool AutoRoute { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether Mihomo detects the active network interface.
    /// </summary>
    [YamlMember(Alias = "auto-detect-interface")]
    public bool AutoDetectInterface { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether strict routing is enabled.
    /// </summary>
    [YamlMember(Alias = "strict-route")]
    public bool StrictRoute { get; set; }

    /// <summary>
    /// Gets or sets DNS destinations that TUN intercepts.
    /// </summary>
    [YamlMember(Alias = "dns-hijack")]
    public List<string> DnsHijack { get; set; } = [];
}
