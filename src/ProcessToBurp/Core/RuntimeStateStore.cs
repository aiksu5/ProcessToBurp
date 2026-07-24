using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProcessToBurp.Core;

/// <summary>
/// Atomically writes ACL-protected, non-secret Mihomo state under the per-user runtime directory.
/// </summary>
public sealed class RuntimeStateStore : IRuntimeStateStore
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
    };

    private readonly AppPaths _appPaths;
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    /// <summary>
    /// Initializes a protected runtime-state store.
    /// </summary>
    /// <param name="appPaths">The per-user runtime paths used for state files.</param>
    public RuntimeStateStore(AppPaths appPaths)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
    }

    /// <inheritdoc />
    public Task WriteCoreProcessStateAsync(MihomoCoreProcessState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        ValidateCoreProcessState(state);
        return WriteAsync(state, _appPaths.CoreProcessStateFilePath, cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteRuntimeContextAsync(MihomoRuntimeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ValidateRuntimeContext(context);
        return WriteAsync(context, _appPaths.RuntimeContextFilePath, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<RuntimeStateReadResult<MihomoCoreProcessState>> ReadCoreProcessStateAsync(
        CancellationToken cancellationToken)
    {
        var statePath = _appPaths.CoreProcessStateFilePath;
        if (!File.Exists(statePath))
        {
            return new RuntimeStateReadResult<MihomoCoreProcessState>(value: null, fileExists: false, errorMessage: null);
        }

        try
        {
            await using var stream = new FileStream(
                statePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 16 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            var state = await JsonSerializer.DeserializeAsync<MihomoCoreProcessState>(
                stream,
                SerializerOptions,
                cancellationToken).ConfigureAwait(false);
            if (state is null)
            {
                return new RuntimeStateReadResult<MihomoCoreProcessState>(null, fileExists: true, "Mihomo PID 状态文件为空。");
            }

            try
            {
                ValidateCoreProcessState(state);
                return new RuntimeStateReadResult<MihomoCoreProcessState>(state, fileExists: true, errorMessage: null);
            }
            catch (ArgumentException)
            {
                return new RuntimeStateReadResult<MihomoCoreProcessState>(null, fileExists: true, "Mihomo PID 状态文件不完整。");
            }
        }
        catch (JsonException)
        {
            return new RuntimeStateReadResult<MihomoCoreProcessState>(null, fileExists: true, "Mihomo PID 状态文件不是有效 JSON。");
        }
        catch (IOException exception)
        {
            return new RuntimeStateReadResult<MihomoCoreProcessState>(null, fileExists: true, $"无法读取 Mihomo PID 状态：{exception.GetType().Name}。");
        }
        catch (UnauthorizedAccessException exception)
        {
            return new RuntimeStateReadResult<MihomoCoreProcessState>(null, fileExists: true, $"没有读取 Mihomo PID 状态的权限：{exception.GetType().Name}。");
        }
    }

    /// <inheritdoc />
    public void TryDeleteCoreProcessState()
    {
        TryDelete(_appPaths.CoreProcessStateFilePath);
    }

    /// <inheritdoc />
    public void TryDeleteRuntimeContext()
    {
        TryDelete(_appPaths.RuntimeContextFilePath);
    }

    private static void TryDelete(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (IOException)
        {
            // A later repair operation can safely remove stale state after a transient file-system failure.
        }
        catch (UnauthorizedAccessException)
        {
            // A later repair operation can safely remove stale state after a transient permission failure.
        }
    }

    private async Task WriteAsync<T>(T value, string destinationPath, CancellationToken cancellationToken)
    {
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _appPaths.EnsureDirectories();
            var fullDestinationPath = EnsureRuntimeStatePath(destinationPath);
            var temporaryPath = $"{fullDestinationPath}.{Guid.NewGuid():N}.tmp";
            var backupPath = $"{fullDestinationPath}.bak";

            try
            {
                var payload = JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);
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

                if (File.Exists(fullDestinationPath))
                {
                    File.Replace(temporaryPath, fullDestinationPath, backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(temporaryPath, fullDestinationPath);
                }

                RestrictFileAccess(fullDestinationPath);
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

    private string EnsureRuntimeStatePath(string statePath)
    {
        var fullRuntimeDirectory = Path.GetFullPath(_appPaths.RuntimeDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullStatePath = Path.GetFullPath(statePath);

        if (!fullStatePath.StartsWith(fullRuntimeDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("运行状态文件必须位于 ProcessToBurp runtime 目录。");
        }

        return fullStatePath;
    }

    private static void ValidateCoreProcessState(MihomoCoreProcessState state)
    {
        if (state.ProcessId <= 0 || state.StartedAtUtc == default ||
            string.IsNullOrWhiteSpace(state.ExecutablePath) || string.IsNullOrWhiteSpace(state.ExecutableSha256))
        {
            throw new ArgumentException("Mihomo Core 运行状态不完整。", nameof(state));
        }
    }

    private static void ValidateRuntimeContext(MihomoRuntimeContext context)
    {
        if (context.ProcessId <= 0 || context.ControllerPort is < 1 or > 65535 ||
            context.StartedAtUtc == default || string.IsNullOrWhiteSpace(context.CoreVersion))
        {
            throw new ArgumentException("Mihomo 运行上下文不完整。", nameof(context));
        }
    }

    private static void RestrictFileAccess(string filePath)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var currentUserSid = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("当前 Windows 用户 SID 不可用。");
        var administratorsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var security = new FileSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(
            currentUserSid,
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(
            administratorsSid,
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        new FileInfo(filePath).SetAccessControl(security);
    }
}
