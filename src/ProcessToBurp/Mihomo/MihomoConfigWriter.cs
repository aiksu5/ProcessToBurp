using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using ProcessToBurp.Core;
using ProcessToBurp.Mihomo.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Serializes typed Mihomo configuration documents and atomically replaces protected runtime files.
/// </summary>
public sealed class MihomoConfigWriter : IMihomoConfigWriter, IDisposable
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths _appPaths;
    private readonly ISerializer _serializer;
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoConfigWriter"/> class.
    /// </summary>
    /// <param name="appPaths">The runtime paths in which configuration files are stored.</param>
    public MihomoConfigWriter(AppPaths appPaths)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _serializer = new SerializerBuilder()
            .WithEnumNamingConvention(CamelCaseNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .DisableAliases()
            .Build();
    }

    /// <inheritdoc />
    public Task<MihomoConfigWriteResult> WriteRunningConfigAsync(
        MihomoConfig config,
        CancellationToken cancellationToken)
    {
        return WriteAsync(config, _appPaths.RunningConfigFilePath, cancellationToken);
    }

    /// <inheritdoc />
    public Task<MihomoConfigWriteResult> WriteShutdownConfigAsync(
        MihomoConfig config,
        CancellationToken cancellationToken)
    {
        return WriteAsync(config, _appPaths.ShutdownConfigFilePath, cancellationToken);
    }

    /// <summary>
    /// Releases the gate used to serialize configuration writes.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _writeGate.Dispose();
        _disposed = true;
    }

    private async Task<MihomoConfigWriteResult> WriteAsync(
        MihomoConfig config,
        string configurationPath,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ThrowIfDisposed();
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _appPaths.EnsureDirectories();
            var fullConfigurationPath = EnsureRuntimeConfigurationPath(configurationPath);
            var temporaryPath = $"{fullConfigurationPath}.tmp";
            var backupPath = $"{fullConfigurationPath}.bak";
            var yaml = _serializer.Serialize(config);

            try
            {
                await WriteTemporaryFileAsync(temporaryPath, yaml, cancellationToken).ConfigureAwait(false);

                var replacedExistingFile = File.Exists(fullConfigurationPath);
                if (replacedExistingFile)
                {
                    File.Replace(temporaryPath, fullConfigurationPath, backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(temporaryPath, fullConfigurationPath);
                }

                RestrictFileAccess(fullConfigurationPath);
                return new MihomoConfigWriteResult(
                    fullConfigurationPath,
                    replacedExistingFile ? backupPath : null);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
        finally
        {
            _writeGate.Release();
        }
    }

    private static async Task WriteTemporaryFileAsync(
        string temporaryPath,
        string yaml,
        CancellationToken cancellationToken)
    {
        var payload = Utf8WithoutBom.GetBytes(yaml);

        await using var stream = new FileStream(
            temporaryPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 16 * 1024,
            FileOptions.Asynchronous | FileOptions.WriteThrough);

        await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        stream.Flush(flushToDisk: true);
    }

    private string EnsureRuntimeConfigurationPath(string configurationPath)
    {
        var fullRuntimeDirectory = Path.GetFullPath(_appPaths.RuntimeDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullConfigurationPath = Path.GetFullPath(configurationPath);

        if (!fullConfigurationPath.StartsWith(fullRuntimeDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Mihomo configuration files must remain in the ProcessToBurp runtime directory.");
        }

        return fullConfigurationPath;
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
