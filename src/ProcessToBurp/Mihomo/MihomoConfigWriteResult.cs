namespace ProcessToBurp.Mihomo;

/// <summary>
/// Describes an atomically persisted Mihomo configuration file.
/// </summary>
public sealed class MihomoConfigWriteResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoConfigWriteResult"/> class.
    /// </summary>
    /// <param name="configurationPath">The configuration file that was replaced.</param>
    /// <param name="backupPath">The prior configuration backup path when a previous file existed.</param>
    public MihomoConfigWriteResult(string configurationPath, string? backupPath)
    {
        ConfigurationPath = configurationPath ?? throw new ArgumentNullException(nameof(configurationPath));
        BackupPath = backupPath;
    }

    /// <summary>
    /// Gets the full configuration path that was written.
    /// </summary>
    public string ConfigurationPath { get; }

    /// <summary>
    /// Gets the full backup path when an existing configuration was replaced; otherwise, <see langword="null"/>.
    /// </summary>
    public string? BackupPath { get; }
}
