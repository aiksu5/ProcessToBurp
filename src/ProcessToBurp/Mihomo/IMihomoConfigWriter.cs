using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Serializes Mihomo configurations to the protected runtime directory.
/// </summary>
public interface IMihomoConfigWriter
{
    /// <summary>
    /// Serializes and atomically replaces the active Mihomo configuration.
    /// </summary>
    /// <param name="config">The configuration to persist.</param>
    /// <param name="cancellationToken">A token that cancels the asynchronous write before replacement.</param>
    /// <returns>The completed write details.</returns>
    Task<MihomoConfigWriteResult> WriteRunningConfigAsync(
        MihomoConfig config,
        CancellationToken cancellationToken);

    /// <summary>
    /// Serializes and atomically replaces the TUN-disabled shutdown configuration.
    /// </summary>
    /// <param name="config">The shutdown configuration to persist.</param>
    /// <param name="cancellationToken">A token that cancels the asynchronous write before replacement.</param>
    /// <returns>The completed write details.</returns>
    Task<MihomoConfigWriteResult> WriteShutdownConfigAsync(
        MihomoConfig config,
        CancellationToken cancellationToken);
}
