using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Coordinates safe shutdown of a running Mihomo TUN session.
/// </summary>
public interface IMihomoShutdownService
{
    /// <summary>
    /// Stops monitoring, requests TUN disablement, closes connections, terminates the core, and clears runtime state.
    /// </summary>
    /// <param name="settings">The settings used to construct the TUN-disabled shutdown configuration.</param>
    /// <param name="controllerPort">The active local controller port.</param>
    /// <param name="secret">The active per-session controller secret.</param>
    /// <param name="stopMonitorsAsync">An optional callback that stops active WebSocket monitoring tasks.</param>
    /// <param name="cancellationToken">A token passed to cancellable monitor and API waits; core termination still proceeds.</param>
    /// <returns>The completed shutdown result, including non-fatal warnings.</returns>
    Task<MihomoShutdownResult> ShutdownAsync(
        AppSettings settings,
        int controllerPort,
        string secret,
        Func<CancellationToken, Task>? stopMonitorsAsync,
        CancellationToken cancellationToken);
}
