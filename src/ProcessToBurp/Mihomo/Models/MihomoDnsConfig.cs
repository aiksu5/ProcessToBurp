using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents DNS behavior used by Mihomo while TUN is active.
/// </summary>
public sealed class MihomoDnsConfig
{
    /// <summary>
    /// Gets or sets a value indicating whether Mihomo DNS is enabled.
    /// </summary>
    [YamlMember(Alias = "enable")]
    public bool Enable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether DNS resolves IPv6 records.
    /// </summary>
    [YamlMember(Alias = "ipv6")]
    public bool Ipv6 { get; set; }

    /// <summary>
    /// Gets or sets the enhanced DNS mode.
    /// </summary>
    [YamlMember(Alias = "enhanced-mode")]
    public string EnhancedMode { get; set; } = "fake-ip";

    /// <summary>
    /// Gets or sets the CIDR range assigned to fake IP addresses.
    /// </summary>
    [YamlMember(Alias = "fake-ip-range")]
    public string FakeIpRange { get; set; } = "198.18.0.1/16";

    /// <summary>
    /// Gets or sets host patterns that must not receive fake IP addresses.
    /// </summary>
    [YamlMember(Alias = "fake-ip-filter")]
    public List<string> FakeIpFilter { get; set; } = [];

    /// <summary>
    /// Gets or sets Mihomo DNS upstream servers.
    /// </summary>
    [YamlMember(Alias = "nameserver")]
    public List<string> Nameserver { get; set; } = [];
}
