namespace ProcessToBurp.Mihomo;

/// <summary>
/// Manages the validated Mihomo child process lifecycle without performing API readiness checks.
/// </summary>
public interface IMihomoCoreManager
{
    /// <summary>
    /// Gets a value indicating whether a managed Mihomo process is currently running.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Occurs when Mihomo emits a standard-output or standard-error line.
    /// </summary>
    event EventHandler<MihomoCoreOutputEventArgs>? OutputReceived;

    /// <summary>
    /// Occurs when the managed Mihomo process exits.
    /// </summary>
    event EventHandler<MihomoCoreExitedEventArgs>? Exited;

    /// <summary>
    /// Validates and starts Mihomo using a generated runtime configuration.
    /// </summary>
    /// <param name="configurationPath">The generated configuration file in the ProcessToBurp runtime directory.</param>
    /// <param name="cancellationToken">A token that cancels validation or startup before the core is owned.</param>
    /// <returns>The immediate child-process start result. API and TUN readiness require a later API check.</returns>
    Task<MihomoCoreStartResult> StartAsync(string configurationPath, CancellationToken cancellationToken);

    /// <summary>
    /// Terminates the managed Mihomo child process after the caller has disabled TUN through its API.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the child process to exit.</param>
    /// <returns>A task that completes after the managed core has been terminated or was already absent.</returns>
    Task StopAsync(CancellationToken cancellationToken);
}
