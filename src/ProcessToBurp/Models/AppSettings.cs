namespace ProcessToBurp.Models;

/// <summary>
/// Represents the user-configurable ProcessToBurp settings persisted between sessions.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// Gets or sets the loopback host on which Burp Suite accepts its HTTP proxy connections.
    /// </summary>
    public string BurpHost { get; set; } = "127.0.0.1";

    /// <summary>
    /// Gets or sets the TCP port on which Burp Suite accepts its HTTP proxy connections.
    /// </summary>
    public int BurpPort { get; set; } = 8080;

    /// <summary>
    /// Gets or sets the preferred Mihomo external-controller port when automatic selection is disabled.
    /// </summary>
    public int? ControllerPort { get; set; } = 19090;

    /// <summary>
    /// Gets or sets a value indicating whether an available Mihomo controller port is selected automatically.
    /// </summary>
    public bool AutoSelectControllerPort { get; set; } = true;

    /// <summary>
    /// Gets or sets the Mihomo TUN stack implementation.
    /// </summary>
    public string TunStack { get; set; } = "mixed";

    /// <summary>
    /// Gets or sets the selected-process UDP behavior.
    /// </summary>
    public UdpPolicy UdpPolicy { get; set; } = UdpPolicy.RejectForSelectedProcesses;

    /// <summary>
    /// Gets or sets a value indicating whether IPv6 is enabled for Mihomo.
    /// </summary>
    public bool EnableIpv6 { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Mihomo strict routing is enabled.
    /// </summary>
    public bool StrictRoute { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Mihomo traffic sniffing is enabled.
    /// </summary>
    public bool EnableSniffer { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether minimizing the main window hides it in the notification area.
    /// </summary>
    public bool MinimizeToTray { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether closing the main window hides it in the notification area.
    /// </summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether saved process rules are restored when the application starts.
    /// </summary>
    public bool RestorePreviousRules { get; set; } = true;

    /// <summary>
    /// Gets or sets the Mihomo log level.
    /// </summary>
    public string LogLevel { get; set; } = "info";

    /// <summary>
    /// Gets or sets the process rules retained for convenient reuse in later sessions.
    /// </summary>
    public List<ProcessRule> SavedRules { get; set; } = [];
}
