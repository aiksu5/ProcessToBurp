using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProcessToBurp.Core;
using ProcessToBurp.Models;

namespace ProcessToBurp.Configuration;

/// <summary>
/// Provides serialized, atomic persistence for <see cref="AppSettings"/>.
/// </summary>
public sealed class SettingsManager : ISettingsManager, IDisposable
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths _appPaths;
    private readonly JsonSerializerOptions _serializerOptions;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsManager"/> class.
    /// </summary>
    /// <param name="appPaths">The canonical per-user locations used for settings storage.</param>
    public SettingsManager(AppPaths appPaths)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _serializerOptions = CreateSerializerOptions();
    }

    /// <inheritdoc />
    public async Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _appPaths.EnsureDirectories();

            if (!File.Exists(_appPaths.SettingsFilePath))
            {
                var defaultSettings = new AppSettings();
                await SaveCoreAsync(defaultSettings, cancellationToken).ConfigureAwait(false);
                return new SettingsLoadResult(defaultSettings, recoveredFromInvalidFile: false, invalidSettingsFilePath: null);
            }

            try
            {
                await using var stream = new FileStream(
                    _appPaths.SettingsFilePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 16 * 1024,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);

                var settings = await JsonSerializer.DeserializeAsync<AppSettings>(
                    stream,
                    _serializerOptions,
                    cancellationToken).ConfigureAwait(false);

                if (settings is null)
                {
                    throw new JsonException("The settings document must contain a JSON object.");
                }

                settings.SavedRules ??= [];
                return new SettingsLoadResult(settings, recoveredFromInvalidFile: false, invalidSettingsFilePath: null);
            }
            catch (JsonException)
            {
                var invalidSettingsFilePath = CreateInvalidSettingsFilePath();
                File.Move(_appPaths.SettingsFilePath, invalidSettingsFilePath);

                var defaultSettings = new AppSettings();
                await SaveCoreAsync(defaultSettings, cancellationToken).ConfigureAwait(false);
                return new SettingsLoadResult(defaultSettings, recoveredFromInvalidFile: true, invalidSettingsFilePath);
            }
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _appPaths.EnsureDirectories();
            await SaveCoreAsync(settings, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Releases resources used to serialize settings operations.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _operationGate.Dispose();
        _disposed = true;
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
        };

        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private async Task SaveCoreAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var temporaryPath = $"{_appPaths.SettingsFilePath}.{Guid.NewGuid():N}.tmp";
        var backupPath = $"{_appPaths.SettingsFilePath}.bak";

        try
        {
            var payload = JsonSerializer.SerializeToUtf8Bytes(settings, _serializerOptions);

            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 16 * 1024,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(_appPaths.SettingsFilePath))
            {
                File.Replace(temporaryPath, _appPaths.SettingsFilePath, backupPath, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, _appPaths.SettingsFilePath);
            }

            RestrictFileAccess(_appPaths.SettingsFilePath);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private string CreateInvalidSettingsFilePath()
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmssfff");
        var candidatePath = Path.Combine(
            _appPaths.ApplicationDataDirectory,
            $"settings.invalid.{timestamp}.json");

        return File.Exists(candidatePath)
            ? Path.Combine(
                _appPaths.ApplicationDataDirectory,
                $"settings.invalid.{timestamp}.{Guid.NewGuid():N}.json")
            : candidatePath;
    }

    private static void RestrictFileAccess(string filePath)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var currentUserSid = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("The current Windows user SID is unavailable.");
        var administratorsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var fileSecurity = new FileSecurity();

        fileSecurity.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        fileSecurity.AddAccessRule(new FileSystemAccessRule(
            currentUserSid,
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        fileSecurity.AddAccessRule(new FileSystemAccessRule(
            administratorsSid,
            FileSystemRights.FullControl,
            AccessControlType.Allow));

        new FileInfo(filePath).SetAccessControl(fileSecurity);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
