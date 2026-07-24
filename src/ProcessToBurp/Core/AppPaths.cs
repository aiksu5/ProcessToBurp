namespace ProcessToBurp.Core;

/// <summary>
/// Provides the canonical installation and per-user data locations used by ProcessToBurp.
/// </summary>
public sealed class AppPaths
{
    /// <summary>
    /// Gets the product directory name used beneath the user's local application-data folder.
    /// </summary>
    public const string ApplicationDirectoryName = "ProcessToBurp";

    /// <summary>
    /// Initializes a new instance of <see cref="AppPaths"/>.
    /// </summary>
    /// <param name="localApplicationDataDirectory">
    /// An optional local application-data root. Supplying this is useful for isolated hosts;
    /// production code should use the default value.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when Windows does not provide a local application-data folder.
    /// </exception>
    public AppPaths(string? localApplicationDataDirectory = null)
    {
        var localApplicationData = localApplicationDataDirectory
            ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            throw new InvalidOperationException("The local application-data directory is unavailable.");
        }

        ApplicationDataDirectory = Path.Combine(localApplicationData, ApplicationDirectoryName);
        SettingsFilePath = Path.Combine(ApplicationDataDirectory, "settings.json");

        RuntimeDirectory = Path.Combine(ApplicationDataDirectory, "runtime");
        RunningConfigFilePath = Path.Combine(RuntimeDirectory, "config.yaml");
        ShutdownConfigFilePath = Path.Combine(RuntimeDirectory, "config.shutdown.yaml");
        CoreProcessStateFilePath = Path.Combine(RuntimeDirectory, "core.pid.json");
        RuntimeContextFilePath = Path.Combine(RuntimeDirectory, "runtime.json");

        MihomoHomeDirectory = Path.Combine(ApplicationDataDirectory, "mihomo");
        MihomoCacheFilePath = Path.Combine(MihomoHomeDirectory, "cache.db");
        LogsDirectory = Path.Combine(ApplicationDataDirectory, "logs");

        InstallationDirectory = AppContext.BaseDirectory;
        ThirdPartyDirectory = Path.Combine(InstallationDirectory, "ThirdParty");
        MihomoExecutablePath = Path.Combine(ThirdPartyDirectory, "mihomo.exe");
        MihomoManifestPath = Path.Combine(ThirdPartyDirectory, "mihomo-manifest.json");
        MihomoLicensePath = Path.Combine(ThirdPartyDirectory, "mihomo-LICENSE.txt");
    }

    /// <summary>
    /// Gets the root directory for mutable, per-user application data.
    /// </summary>
    public string ApplicationDataDirectory { get; }

    /// <summary>
    /// Gets the persistent user-settings file location.
    /// </summary>
    public string SettingsFilePath { get; }

    /// <summary>
    /// Gets the directory that stores transient core configuration and state.
    /// </summary>
    public string RuntimeDirectory { get; }

    /// <summary>
    /// Gets the active Mihomo configuration file location.
    /// </summary>
    public string RunningConfigFilePath { get; }

    /// <summary>
    /// Gets the Mihomo configuration used to turn TUN off before shutdown.
    /// </summary>
    public string ShutdownConfigFilePath { get; }

    /// <summary>
    /// Gets the file that records the Mihomo process launched by this application.
    /// </summary>
    public string CoreProcessStateFilePath { get; }

    /// <summary>
    /// Gets the file that records non-secret runtime context for diagnostics and recovery.
    /// </summary>
    public string RuntimeContextFilePath { get; }

    /// <summary>
    /// Gets the Mihomo working directory, including its cache database.
    /// </summary>
    public string MihomoHomeDirectory { get; }

    /// <summary>
    /// Gets the Mihomo cache database location.
    /// </summary>
    public string MihomoCacheFilePath { get; }

    /// <summary>
    /// Gets the directory for application and Mihomo log files.
    /// </summary>
    public string LogsDirectory { get; }

    /// <summary>
    /// Gets the immutable application installation directory.
    /// </summary>
    public string InstallationDirectory { get; }

    /// <summary>
    /// Gets the directory that contains bundled third-party artifacts.
    /// </summary>
    public string ThirdPartyDirectory { get; }

    /// <summary>
    /// Gets the expected bundled Mihomo executable path.
    /// </summary>
    public string MihomoExecutablePath { get; }

    /// <summary>
    /// Gets the expected bundled Mihomo manifest path.
    /// </summary>
    public string MihomoManifestPath { get; }

    /// <summary>
    /// Gets the expected bundled Mihomo license path.
    /// </summary>
    public string MihomoLicensePath { get; }

    /// <summary>
    /// Creates every mutable application-data directory required before runtime files are written.
    /// </summary>
    public void EnsureDirectories()
    {
        Directory.CreateDirectory(ApplicationDataDirectory);
        Directory.CreateDirectory(RuntimeDirectory);
        Directory.CreateDirectory(MihomoHomeDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    /// <summary>
    /// Gets the application-log path for a specific local calendar day.
    /// </summary>
    /// <param name="date">The local day represented by the log file.</param>
    /// <returns>The full application-log file path.</returns>
    public string GetApplicationLogFilePath(DateOnly date)
    {
        return Path.Combine(LogsDirectory, $"ProcessToBurp-{date:yyyy-MM-dd}.log");
    }

    /// <summary>
    /// Gets the Mihomo-log path for a specific local calendar day.
    /// </summary>
    /// <param name="date">The local day represented by the log file.</param>
    /// <returns>The full Mihomo-log file path.</returns>
    public string GetMihomoLogFilePath(DateOnly date)
    {
        return Path.Combine(LogsDirectory, $"mihomo-{date:yyyy-MM-dd}.log");
    }
}
