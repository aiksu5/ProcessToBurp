namespace ProcessToBurp.Core;

/// <summary>
/// Represents the ProcessToBurp runtime state machine.
/// </summary>
public enum AppRunState
{
    /// <summary>
    /// No Mihomo process is managed by the application.
    /// </summary>
    Stopped,

    /// <summary>
    /// Settings, Burp, ports, and generated configuration are being prepared.
    /// </summary>
    Preparing,

    /// <summary>
    /// The validated Mihomo child process is being created.
    /// </summary>
    StartingCore,

    /// <summary>
    /// The controller waits for Mihomo API and TUN readiness confirmation.
    /// </summary>
    WaitingForApi,

    /// <summary>
    /// TUN is active and monitors may be running.
    /// </summary>
    Running,

    /// <summary>
    /// A live Mihomo configuration reload is in progress.
    /// </summary>
    ApplyingRules,

    /// <summary>
    /// The application is stopping monitors, disabling TUN, and terminating the core.
    /// </summary>
    Stopping,

    /// <summary>
    /// A lifecycle operation failed and requires retry or safe shutdown.
    /// </summary>
    Faulted
}
