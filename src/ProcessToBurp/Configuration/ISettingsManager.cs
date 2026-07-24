using ProcessToBurp.Models;

namespace ProcessToBurp.Configuration;

/// <summary>
/// Loads and persists user settings for ProcessToBurp.
/// </summary>
public interface ISettingsManager
{
    /// <summary>
    /// Loads user settings, recovering to defaults when the settings file contains invalid JSON.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the asynchronous operation.</param>
    /// <returns>The settings and recovery details.</returns>
    Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Saves user settings using an atomic replacement in the application-data directory.
    /// </summary>
    /// <param name="settings">The settings to persist.</param>
    /// <param name="cancellationToken">A token that cancels the asynchronous operation.</param>
    /// <returns>A task that completes when the settings have been durably written.</returns>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}
