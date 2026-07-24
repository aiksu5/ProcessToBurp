using System.ComponentModel;
using System.Diagnostics;
using ProcessToBurp.Core;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Starts a validated Mihomo executable as a protected child process and reports process output and exits.
/// </summary>
public sealed class MihomoCoreManager : IMihomoCoreManager, IDisposable
{
    private static readonly TimeSpan ImmediateExitWindow = TimeSpan.FromMilliseconds(300);
    private readonly AppPaths _appPaths;
    private readonly ICoreManifestService _coreManifestService;
    private readonly Func<MihomoJobObject> _jobObjectFactory;
    private readonly IRuntimeStateStore _runtimeStateStore;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private readonly object _stateLock = new();
    private Process? _process;
    private MihomoJobObject? _jobObject;
    private bool _stopping;
    private bool _helpValidated;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoCoreManager"/> class.
    /// </summary>
    /// <param name="appPaths">The installation and runtime paths used by the core.</param>
    /// <param name="coreManifestService">The service that validates the bundled core before launch.</param>
    /// <param name="jobObjectFactory">The factory that creates a lifetime-protection job for a started core.</param>
    /// <param name="runtimeStateStore">The protected store that records the owned child process for safe recovery.</param>
    public MihomoCoreManager(
        AppPaths appPaths,
        ICoreManifestService? coreManifestService = null,
        Func<MihomoJobObject>? jobObjectFactory = null,
        IRuntimeStateStore? runtimeStateStore = null)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _coreManifestService = coreManifestService ?? new CoreManifestService(_appPaths);
        _jobObjectFactory = jobObjectFactory ?? (() => new MihomoJobObject());
        _runtimeStateStore = runtimeStateStore ?? new RuntimeStateStore(_appPaths);
    }

    /// <inheritdoc />
    public bool IsRunning
    {
        get
        {
            lock (_stateLock)
            {
                return IsProcessRunning(_process);
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<MihomoCoreOutputEventArgs>? OutputReceived;

    /// <inheritdoc />
    public event EventHandler<MihomoCoreExitedEventArgs>? Exited;

    /// <inheritdoc />
    public async Task<MihomoCoreStartResult> StartAsync(string configurationPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configurationPath);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (IsRunning)
            {
                return Failure("Mihomo 已在运行。", validationResult: null);
            }

            var validationResult = await _coreManifestService.ValidateAsync(cancellationToken).ConfigureAwait(false);
            if (!validationResult.IsValid)
            {
                return Failure(validationResult.ErrorMessage ?? "Mihomo 核心验证失败。", validationResult);
            }

            var fullConfigurationPath = ValidateConfigurationPath(configurationPath);
            if (!File.Exists(fullConfigurationPath))
            {
                return Failure("未找到 Mihomo 运行配置。", validationResult);
            }

            var helpError = await EnsureHelpValidatedAsync(cancellationToken).ConfigureAwait(false);
            if (helpError is not null)
            {
                return Failure(helpError, validationResult);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var process = new Process
            {
                StartInfo = CreateStartInfo(fullConfigurationPath),
                EnableRaisingEvents = false
            };
            AttachProcessEvents(process);

            try
            {
                if (!process.Start())
                {
                    DetachProcessEvents(process);
                    process.Dispose();
                    return Failure("无法启动 mihomo.exe。", validationResult);
                }

                MihomoJobObject? jobObject = null;
                try
                {
                    jobObject = _jobObjectFactory();
                    jobObject.Assign(process);
                }
                catch
                {
                    jobObject?.Dispose();
                    TerminateProcess(process);
                    DetachProcessEvents(process);
                    process.Dispose();
                    throw;
                }

                lock (_stateLock)
                {
                    _process = process;
                    _jobObject = jobObject;
                    _stopping = false;
                }

                process.EnableRaisingEvents = true;
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await Task.Delay(ImmediateExitWindow).ConfigureAwait(false);
                if (!IsProcessRunning(process))
                {
                    var exitCode = GetExitCode(process);
                    CompleteProcessExit(process);
                    DetachProcessEvents(process);
                    process.Dispose();
                    return Failure($"mihomo.exe 在启动后立即退出（退出码 {exitCode?.ToString() ?? "未知"}）。", validationResult);
                }

                try
                {
                    await _runtimeStateStore.WriteCoreProcessStateAsync(
                        new MihomoCoreProcessState
                        {
                            ProcessId = process.Id,
                            StartedAtUtc = GetProcessStartTimeUtc(process),
                            ExecutablePath = _appPaths.MihomoExecutablePath,
                            ExecutableSha256 = validationResult.ActualSha256 ?? string.Empty
                        },
                        CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    lock (_stateLock)
                    {
                        _stopping = true;
                    }

                    TerminateProcess(process);
                    CompleteProcessExit(process);
                    DetachProcessEvents(process);
                    process.Dispose();
                    return Failure($"无法记录 Mihomo Core 运行状态：{exception.GetType().Name}。", validationResult);
                }

                return new MihomoCoreStartResult(
                    started: true,
                    process.Id,
                    validationResult.Manifest?.Version,
                    errorMessage: null,
                    validationResult);
            }
            catch (Win32Exception exception)
            {
                return Failure($"无法启动或保护 mihomo.exe：{exception.Message}", validationResult);
            }
            catch (InvalidOperationException exception)
            {
                return Failure($"mihomo.exe 启动失败：{exception.Message}", validationResult);
            }
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            Process? process;
            lock (_stateLock)
            {
                process = _process;
                _stopping = process is not null;
            }

            if (process is null)
            {
                return;
            }

            try
            {
                if (IsProcessRunning(process))
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            catch (InvalidOperationException)
            {
                // The process exited between the state check and termination.
            }
            finally
            {
                CompleteProcessExit(process);
                DetachProcessEvents(process);
                process.Dispose();
            }
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Releases the Job Object and terminates a still-running core without performing a network-safe API shutdown.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Process? process;
        MihomoJobObject? jobObject;

        lock (_stateLock)
        {
            process = _process;
            jobObject = _jobObject;
            _process = null;
            _jobObject = null;
            _stopping = true;
        }

        jobObject?.Dispose();
        _runtimeStateStore.TryDeleteCoreProcessState();

        if (process is not null)
        {
            DetachProcessEvents(process);
            process.Dispose();
        }

        _operationGate.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private ProcessStartInfo CreateStartInfo(string configurationPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _appPaths.MihomoExecutablePath,
            WorkingDirectory = _appPaths.MihomoHomeDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("-d");
        startInfo.ArgumentList.Add(_appPaths.MihomoHomeDirectory);
        startInfo.ArgumentList.Add("-f");
        startInfo.ArgumentList.Add(configurationPath);
        startInfo.Environment["SAFE_PATHS"] = _appPaths.RuntimeDirectory;
        return startInfo;
    }

    private async Task<string?> EnsureHelpValidatedAsync(CancellationToken cancellationToken)
    {
        if (_helpValidated)
        {
            return null;
        }

        using var helpProcess = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _appPaths.MihomoExecutablePath,
                WorkingDirectory = _appPaths.MihomoHomeDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        helpProcess.StartInfo.ArgumentList.Add("-h");

        try
        {
            if (!helpProcess.Start())
            {
                return "无法执行 mihomo.exe -h。";
            }

            var standardOutputTask = helpProcess.StandardOutput.ReadToEndAsync(cancellationToken);
            var standardErrorTask = helpProcess.StandardError.ReadToEndAsync(cancellationToken);
            await helpProcess.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var output = await standardOutputTask.ConfigureAwait(false);
            var errorOutput = await standardErrorTask.ConfigureAwait(false);

            if (helpProcess.ExitCode != 0)
            {
                return $"mihomo.exe -h 返回退出码 {helpProcess.ExitCode}。";
            }

            if (string.IsNullOrWhiteSpace(output) && string.IsNullOrWhiteSpace(errorOutput))
            {
                return "mihomo.exe -h 未返回帮助信息。";
            }

            _helpValidated = true;
            return null;
        }
        catch (Win32Exception exception)
        {
            return $"无法执行 mihomo.exe -h：{exception.Message}";
        }
        catch (InvalidOperationException exception)
        {
            return $"mihomo.exe -h 执行失败：{exception.Message}";
        }
    }

    private string ValidateConfigurationPath(string configurationPath)
    {
        var fullRuntimeDirectory = Path.GetFullPath(_appPaths.RuntimeDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullConfigurationPath = Path.GetFullPath(configurationPath);

        if (!fullConfigurationPath.StartsWith(fullRuntimeDirectory, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetExtension(fullConfigurationPath), ".yaml", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Mihomo configuration must be a YAML file in the ProcessToBurp runtime directory.", nameof(configurationPath));
        }

        return fullConfigurationPath;
    }

    private void AttachProcessEvents(Process process)
    {
        process.OutputDataReceived += Process_OutputDataReceived;
        process.ErrorDataReceived += Process_ErrorDataReceived;
        process.Exited += Process_Exited;
    }

    private void DetachProcessEvents(Process process)
    {
        process.OutputDataReceived -= Process_OutputDataReceived;
        process.ErrorDataReceived -= Process_ErrorDataReceived;
        process.Exited -= Process_Exited;
    }

    private void Process_OutputDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (sender is Process process && !string.IsNullOrWhiteSpace(e.Data))
        {
            OutputReceived?.Invoke(this, new MihomoCoreOutputEventArgs(process.Id, e.Data, isError: false));
        }
    }

    private void Process_ErrorDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (sender is Process process && !string.IsNullOrWhiteSpace(e.Data))
        {
            OutputReceived?.Invoke(this, new MihomoCoreOutputEventArgs(process.Id, e.Data, isError: true));
        }
    }

    private void Process_Exited(object? sender, EventArgs e)
    {
        if (sender is Process process)
        {
            CompleteProcessExit(process);
        }
    }

    private void CompleteProcessExit(Process process)
    {
        MihomoJobObject? jobObject;
        bool wasExpected;

        lock (_stateLock)
        {
            if (!ReferenceEquals(_process, process))
            {
                return;
            }

            jobObject = _jobObject;
            _process = null;
            _jobObject = null;
            wasExpected = _stopping;
            _stopping = false;
        }

        jobObject?.Dispose();
        _runtimeStateStore.TryDeleteCoreProcessState();
        Exited?.Invoke(this, new MihomoCoreExitedEventArgs(process.Id, GetExitCode(process), wasExpected));
    }

    private static bool IsProcessRunning(Process? process)
    {
        if (process is null)
        {
            return false;
        }

        try
        {
            return !process.HasExited;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static int? GetExitCode(Process process)
    {
        try
        {
            return process.HasExited ? process.ExitCode : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static DateTimeOffset GetProcessStartTimeUtc(Process process)
    {
        try
        {
            return new DateTimeOffset(process.StartTime.ToUniversalTime());
        }
        catch (InvalidOperationException)
        {
            return DateTimeOffset.UtcNow;
        }
    }

    private static void TerminateProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The child exited before cleanup could terminate it.
        }
    }

    private static MihomoCoreStartResult Failure(
        string errorMessage,
        MihomoCoreValidationResult? validationResult)
    {
        return new MihomoCoreStartResult(
            started: false,
            processId: null,
            version: validationResult?.Manifest?.Version,
            errorMessage,
            validationResult);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
