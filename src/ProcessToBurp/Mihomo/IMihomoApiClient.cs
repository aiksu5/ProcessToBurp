using System.Text.Json;
using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Controls a local, authenticated Mihomo controller API.
/// </summary>
public interface IMihomoApiClient
{
    /// <summary>
    /// Retrieves the running core version and Meta capability flag.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The parsed version response.</returns>
    Task<MihomoVersionInfo> GetVersionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves active configuration information used to verify TUN state.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>The parsed configuration subset.</returns>
    Task<MihomoConfigsInfo> GetConfigsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Reloads a generated configuration file located in the ProcessToBurp runtime directory.
    /// </summary>
    /// <param name="configurationPath">The full generated configuration path.</param>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>A task that completes after Mihomo accepts the reload request.</returns>
    Task ReloadConfigAsync(string configurationPath, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves the current rule payload while preserving unknown fields for later UI presentation.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>A detached JSON payload from the Mihomo API.</returns>
    Task<JsonElement> GetRulesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves the current connection payload while preserving unknown fields for later UI presentation.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>A detached JSON payload from the Mihomo API.</returns>
    Task<JsonElement> GetConnectionsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Closes every active Mihomo connection.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>A task that completes after the controller accepts the operation.</returns>
    Task CloseAllConnectionsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Closes one active Mihomo connection.
    /// </summary>
    /// <param name="connectionId">The connection identifier returned by Mihomo.</param>
    /// <param name="cancellationToken">A token that cancels the request.</param>
    /// <returns>A task that completes after the controller accepts the operation.</returns>
    Task CloseConnectionAsync(string connectionId, CancellationToken cancellationToken);
}
