using ProcessToBurp.Mihomo.Models;
using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Builds validated Mihomo runtime and shutdown configurations from ProcessToBurp settings.
/// </summary>
public interface IMihomoConfigBuilder
{
    /// <summary>
    /// Builds a Mihomo configuration that enables TUN and routes selected process TCP traffic through Burp.
    /// </summary>
    /// <param name="settings">The persisted ProcessToBurp settings.</param>
    /// <param name="rules">The process rules selected for Burp routing.</param>
    /// <param name="controllerPort">The selected available loopback controller port.</param>
    /// <param name="secret">The non-empty random controller secret for this session.</param>
    /// <returns>A complete Mihomo runtime configuration.</returns>
    MihomoConfig BuildRunningConfig(
        AppSettings settings,
        IReadOnlyCollection<ProcessRule> rules,
        int controllerPort,
        string secret);

    /// <summary>
    /// Builds a Mihomo configuration that leaves the controller available while disabling TUN for safe shutdown.
    /// </summary>
    /// <param name="settings">The persisted ProcessToBurp settings.</param>
    /// <param name="controllerPort">The active loopback controller port.</param>
    /// <param name="secret">The non-empty random controller secret for this session.</param>
    /// <returns>A complete Mihomo shutdown configuration.</returns>
    MihomoConfig BuildShutdownConfig(
        AppSettings settings,
        int controllerPort,
        string secret);
}
