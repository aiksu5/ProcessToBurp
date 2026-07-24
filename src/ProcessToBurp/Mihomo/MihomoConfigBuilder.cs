using System.Net;
using ProcessToBurp.Mihomo.Models;
using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Builds loopback-only Mihomo configurations for starting and safely stopping a Burp routing session.
/// </summary>
public sealed class MihomoConfigBuilder : IMihomoConfigBuilder
{
    private static readonly HashSet<string> SupportedTunStacks = new(StringComparer.OrdinalIgnoreCase)
    {
        "mixed",
        "system",
        "gvisor"
    };

    private readonly IMihomoRuleBuilder _ruleBuilder;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoConfigBuilder"/> class.
    /// </summary>
    /// <param name="ruleBuilder">The process-rule generator used for the running configuration.</param>
    public MihomoConfigBuilder(IMihomoRuleBuilder? ruleBuilder = null)
    {
        _ruleBuilder = ruleBuilder ?? new MihomoRuleBuilder();
    }

    /// <inheritdoc />
    public MihomoConfig BuildRunningConfig(
        AppSettings settings,
        IReadOnlyCollection<ProcessRule> rules,
        int controllerPort,
        string secret)
    {
        return BuildRunningConfig(settings, rules, controllerPort, secret, burpDirectRules: null);
    }

    /// <summary>
    /// Builds a running configuration with optional exact process rules that keep the Burp host process direct.
    /// </summary>
    /// <param name="settings">The persisted ProcessToBurp settings.</param>
    /// <param name="rules">The process rules selected for Burp routing.</param>
    /// <param name="controllerPort">The selected available loopback controller port.</param>
    /// <param name="secret">The non-empty random controller secret for this session.</param>
    /// <param name="burpDirectRules">Optional exact Burp process rules that prevent an upstream proxy loop.</param>
    /// <returns>A complete Mihomo runtime configuration.</returns>
    public MihomoConfig BuildRunningConfig(
        AppSettings settings,
        IReadOnlyCollection<ProcessRule> rules,
        int controllerPort,
        string secret,
        IReadOnlyCollection<ProcessRule>? burpDirectRules)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rules);

        var normalizedControllerPort = ValidateControllerPort(controllerPort);
        var normalizedSecret = ValidateSecret(secret);
        var burpHost = ValidateLoopbackBurpHost(settings.BurpHost);
        var burpPort = ValidatePort(settings.BurpPort, nameof(settings.BurpPort));
        var tunStack = ValidateTunStack(settings.TunStack);

        if (!Enum.IsDefined(settings.UdpPolicy))
        {
            throw new ArgumentOutOfRangeException(nameof(settings.UdpPolicy), "The UDP policy is not supported.");
        }

        var generatedRules = _ruleBuilder.Build(rules, settings.UdpPolicy, burpDirectRules);
        var config = CreateBaseConfig(settings, normalizedControllerPort, normalizedSecret, tunStack);
        config.Tun = CreateTunConfig(settings, tunStack, enable: true);
        config.Dns = CreateDnsConfig(settings.EnableIpv6, enable: true);
        config.Sniffer = CreateSnifferConfig(settings.EnableSniffer);
        config.Proxies =
        [
            new MihomoProxyConfig
            {
                Name = "BURP",
                Type = MihomoProxyType.Http,
                Server = burpHost,
                Port = burpPort
            }
        ];
        config.Rules = generatedRules.Rules.ToList();
        return config;
    }

    /// <inheritdoc />
    public MihomoConfig BuildShutdownConfig(AppSettings settings, int controllerPort, string secret)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var normalizedControllerPort = ValidateControllerPort(controllerPort);
        var normalizedSecret = ValidateSecret(secret);
        var tunStack = ValidateTunStack(settings.TunStack);

        var config = CreateBaseConfig(settings, normalizedControllerPort, normalizedSecret, tunStack);
        config.Tun = CreateTunConfig(settings, tunStack, enable: false);
        config.Dns = CreateDnsConfig(settings.EnableIpv6, enable: false);
        config.Sniffer = CreateSnifferConfig(enable: false);
        config.Proxies = [];
        config.Rules = ["MATCH,DIRECT"];
        return config;
    }

    private static MihomoConfig CreateBaseConfig(
        AppSettings settings,
        int controllerPort,
        string secret,
        string tunStack)
    {
        return new MihomoConfig
        {
            Mode = "rule",
            LogLevel = NormalizeLogLevel(settings.LogLevel),
            AllowLan = false,
            BindAddress = "127.0.0.1",
            Ipv6 = settings.EnableIpv6,
            FindProcessMode = "always",
            ExternalController = $"127.0.0.1:{controllerPort}",
            Secret = secret,
            Tun = CreateTunConfig(settings, tunStack, enable: false),
            Dns = CreateDnsConfig(settings.EnableIpv6, enable: false),
            Sniffer = CreateSnifferConfig(enable: false)
        };
    }

    private static MihomoTunConfig CreateTunConfig(AppSettings settings, string tunStack, bool enable)
    {
        return new MihomoTunConfig
        {
            Enable = enable,
            Stack = tunStack,
            Device = "ProcessToBurp",
            AutoRoute = true,
            AutoDetectInterface = true,
            StrictRoute = settings.StrictRoute,
            DnsHijack = enable ? ["any:53", "tcp://any:53"] : []
        };
    }

    private static MihomoDnsConfig CreateDnsConfig(bool enableIpv6, bool enable)
    {
        return new MihomoDnsConfig
        {
            Enable = enable,
            Ipv6 = enableIpv6,
            EnhancedMode = "fake-ip",
            FakeIpRange = "198.18.0.1/16",
            FakeIpFilter = ["*.lan", "*.local", "localhost"],
            Nameserver = enable ? ["system"] : []
        };
    }

    private static MihomoSnifferConfig CreateSnifferConfig(bool enable)
    {
        return new MihomoSnifferConfig
        {
            Enable = enable,
            ForceDnsMapping = enable,
            ParsePureIp = enable,
            OverrideDestination = false,
            Sniff = new MihomoSniffConfig
            {
                Http = new MihomoSniffProtocolConfig
                {
                    Ports = ["80", "8080-8880"],
                    OverrideDestination = true
                },
                Tls = new MihomoSniffProtocolConfig
                {
                    Ports = ["443", "8443"],
                    OverrideDestination = true
                }
            }
        };
    }

    private static int ValidateControllerPort(int controllerPort)
    {
        return ValidatePort(controllerPort, nameof(controllerPort));
    }

    private static int ValidatePort(int port, string parameterName)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(parameterName, "The port must be between 1 and 65535.");
        }

        return port;
    }

    private static string ValidateSecret(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new ArgumentException("The Mihomo controller secret must not be empty.", nameof(secret));
        }

        return secret;
    }

    private static string ValidateLoopbackBurpHost(string burpHost)
    {
        if (!IPAddress.TryParse(burpHost?.Trim(), out var address) || !IPAddress.IsLoopback(address))
        {
            throw new ArgumentException("Burp must listen on an IP loopback address.", nameof(burpHost));
        }

        return address.ToString();
    }

    private static string ValidateTunStack(string tunStack)
    {
        var normalizedStack = tunStack?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedStack) || !SupportedTunStacks.Contains(normalizedStack))
        {
            throw new ArgumentException("The TUN stack must be mixed, system, or gvisor.", nameof(tunStack));
        }

        return normalizedStack.ToLowerInvariant();
    }

    private static string NormalizeLogLevel(string? logLevel)
    {
        return logLevel?.Trim().ToLowerInvariant() switch
        {
            "debug" => "debug",
            "info" => "info",
            "warning" => "warning",
            "error" => "error",
            _ => "info"
        };
    }
}
