using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Performs conservative recovery for a ProcessToBurp Mihomo session that did not shut down cleanly.
/// </summary>
public interface INetworkRepairService
{
    /// <summary>
    /// Repairs only state that can be tied to ProcessToBurp and never resets global Windows networking.
    /// </summary>
    /// <param name="settings">The current settings used to build a TUN-disabled recovery configuration.</param>
    /// <param name="flushDns">Whether to run the optional, explicit <c>ipconfig /flushdns</c> command.</param>
    /// <param name="cancellationToken">A token that cancels cancellable validation and recovery operations.</param>
    /// <returns>The repair outcome and user-safe warnings.</returns>
    Task<NetworkRepairResult> RepairAsync(
        AppSettings settings,
        bool flushDns,
        CancellationToken cancellationToken);
}
