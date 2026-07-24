using YamlDotNet.Serialization;

namespace ProcessToBurp.Mihomo.Models;

/// <summary>
/// Represents an outbound Mihomo proxy.
/// </summary>
public sealed class MihomoProxyConfig
{
    /// <summary>
    /// Gets or sets the proxy name referenced by routing rules.
    /// </summary>
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = "BURP";

    /// <summary>
    /// Gets or sets the outbound proxy protocol.
    /// </summary>
    [YamlMember(Alias = "type")]
    public MihomoProxyType Type { get; set; } = MihomoProxyType.Http;

    /// <summary>
    /// Gets or sets the proxy server host.
    /// </summary>
    [YamlMember(Alias = "server")]
    public string Server { get; set; } = "127.0.0.1";

    /// <summary>
    /// Gets or sets the proxy server TCP port.
    /// </summary>
    [YamlMember(Alias = "port")]
    public int Port { get; set; } = 8080;
}
