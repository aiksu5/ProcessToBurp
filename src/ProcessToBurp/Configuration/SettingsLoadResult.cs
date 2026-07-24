using ProcessToBurp.Models;

namespace ProcessToBurp.Configuration;

/// <summary>
/// Describes the result of loading persistent user settings.
/// </summary>
public sealed class SettingsLoadResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsLoadResult"/> class.
    /// </summary>
    /// <param name="settings">The loaded or newly created settings.</param>
    /// <param name="recoveredFromInvalidFile">Whether invalid JSON was preserved and replaced with defaults.</param>
    /// <param name="invalidSettingsFilePath">The renamed invalid file, when recovery occurred.</param>
    public SettingsLoadResult(
        AppSettings settings,
        bool recoveredFromInvalidFile,
        string? invalidSettingsFilePath)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        RecoveredFromInvalidFile = recoveredFromInvalidFile;
        InvalidSettingsFilePath = invalidSettingsFilePath;
    }

    /// <summary>
    /// Gets the loaded or newly created settings.
    /// </summary>
    public AppSettings Settings { get; }

    /// <summary>
    /// Gets a value indicating whether an invalid settings file was preserved and replaced with defaults.
    /// </summary>
    public bool RecoveredFromInvalidFile { get; }

    /// <summary>
    /// Gets the renamed invalid settings file path when recovery occurred; otherwise, <see langword="null"/>.
    /// </summary>
    public string? InvalidSettingsFilePath { get; }
}
