using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents the complete runtime configuration document passed to Mihomo.
/// </summary>
public sealed class MihomoConfig
{
    /// <summary>
    /// Gets or sets the Mihomo routing mode.
    /// </summary>
    [YamlMember(Alias = "mode")]
    public string Mode { get; set; } = "rule";

    /// <summary>
    /// Gets or sets the Mihomo log level.
    /// </summary>
    [YamlMember(Alias = "log-level")]
    public string LogLevel { get; set; } = "info";

    /// <summary>
    /// Gets or sets a value indicating whether LAN access to the local proxy is enabled.
    /// </summary>
    [YamlMember(Alias = "allow-lan")]
    public bool AllowLan { get; set; }

    /// <summary>
    /// Gets or sets the loopback address to which Mihomo binds local services.
    /// </summary>
    [YamlMember(Alias = "bind-address")]
    public string BindAddress { get; set; } = "127.0.0.1";

    /// <summary>
    /// Gets or sets a value indicating whether IPv6 support is enabled.
    /// </summary>
    [YamlMember(Alias = "ipv6")]
    public bool Ipv6 { get; set; }

    /// <summary>
    /// Gets or sets the process-discovery strategy used for process rules.
    /// </summary>
    [YamlMember(Alias = "find-process-mode")]
    public string FindProcessMode { get; set; } = "always";

    /// <summary>
    /// Gets or sets the loopback REST and WebSocket controller endpoint.
    /// </summary>
    [YamlMember(Alias = "external-controller")]
    public string ExternalController { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the random secret required by the controller endpoint.
    /// </summary>
    [YamlMember(Alias = "secret")]
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets TUN virtual-network configuration.
    /// </summary>
    [YamlMember(Alias = "tun")]
    public MihomoTunConfig Tun { get; set; } = new();

    /// <summary>
    /// Gets or sets DNS configuration used by the TUN network stack.
    /// </summary>
    [YamlMember(Alias = "dns")]
    public MihomoDnsConfig Dns { get; set; } = new();

    /// <summary>
    /// Gets or sets protocol sniffing configuration.
    /// </summary>
    [YamlMember(Alias = "sniffer")]
    public MihomoSnifferConfig Sniffer { get; set; } = new();

    /// <summary>
    /// Gets or sets the available Mihomo outbound proxies.
    /// </summary>
    [YamlMember(Alias = "proxies")]
    public List<MihomoProxyConfig> Proxies { get; set; } = [];

    /// <summary>
    /// Gets or sets ordered Mihomo rule expressions in the native Mihomo rule DSL.
    /// </summary>
    [YamlMember(Alias = "rules")]
    public List<string> Rules { get; set; } = [];
}
