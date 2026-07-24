using System.Diagnostics;
using ProcessToBurp.Configuration;
using ProcessToBurp.Core;
using ProcessToBurp.Models;
using ProcessToBurp.Utilities;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Restores a safe non-TUN Mihomo state without issuing broad Windows network reset commands.
/// </summary>
public sealed class NetworkRepairService : INetworkRepairService
{
    private static readonly TimeSpan RecoveryApiTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan RecoveryApiPollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan ProcessStartTimeTolerance = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DnsFlushTimeout = TimeSpan.FromSeconds(10);
    private readonly AppPaths _appPaths;
    private readonly IRuntimeStateStore _runtimeStateStore;
    private readonly IMihomoConfigBuilder _configBuilder;
    private readonly IMihomoConfigWriter _configWriter;
    private readonly ICoreManifestService _coreManifestService;
    private readonly Func<IMihomoCoreManager> _coreManagerFactory;
    private readonly Func<int, string, IMihomoApiClient> _apiClientFactory;

    /// <summary>
    /// Initializes a conservative network repair service.
    /// </summary>
    /// <param name="appPaths">The installation and per-user runtime paths.</param>
    /// <param name="runtimeStateStore">The protected state store used to identify only ProcessToBurp-owned cores.</param>
    /// <param name="configBuilder">The builder used to create the TUN-disabled recovery configuration.</param>
    /// <param name="configWriter">The protected writer for the recovery configuration.</param>
    /// <param name="coreManifestService">Validates the immutable bundled Core before a recorded PID can be trusted.</param>
    /// <param name="coreManagerFactory">Creates an isolated temporary core manager for the recovery configuration.</param>
    /// <param name="apiClientFactory">Creates an authenticated loopback API client for the temporary core.</param>
    public NetworkRepairService(
        AppPaths appPaths,
        IRuntimeStateStore runtimeStateStore,
        IMihomoConfigBuilder configBuilder,
        IMihomoConfigWriter configWriter,
        ICoreManifestService? coreManifestService = null,
        Func<IMihomoCoreManager>? coreManagerFactory = null,
        Func<int, string, IMihomoApiClient>? apiClientFactory = null)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _runtimeStateStore = runtimeStateStore ?? throw new ArgumentNullException(nameof(runtimeStateStore));
        _configBuilder = configBuilder ?? throw new ArgumentNullException(nameof(configBuilder));
        _configWriter = configWriter ?? throw new ArgumentNullException(nameof(configWriter));
        _coreManifestService = coreManifestService ?? new CoreManifestService(_appPaths);
        _coreManagerFactory = coreManagerFactory ?? (() => new MihomoCoreManager(_appPaths, runtimeStateStore: _runtimeStateStore));
        _apiClientFactory = apiClientFactory ?? ((port, secret) => new MihomoApiClient(_appPaths, port, secret));
    }

    /// <inheritdoc />
    public async Task<NetworkRepairResult> RepairAsync(
        AppSettings settings,
        bool flushDns,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var warnings = new List<string>();
        var recordedCoreTerminated = await TerminateRecordedCoreAsync(warnings, cancellationToken).ConfigureAwait(false);

        _runtimeStateStore.TryDeleteCoreProcessState();
        _runtimeStateStore.TryDeleteRuntimeContext();

        var shutdownConfigurationConfirmed = await ConfirmShutdownConfigurationAsync(
            settings,
            warnings,
            cancellationToken).ConfigureAwait(false);
        var dnsFlushed = flushDns && await FlushDnsAsync(warnings, cancellationToken).ConfigureAwait(false);

        return new NetworkRepairResult(
            recordedCoreTerminated,
            shutdownConfigurationConfirmed,
            dnsFlushed,
            warnings);
    }

    private async Task<bool> TerminateRecordedCoreAsync(ICollection<string> warnings, CancellationToken cancellationToken)
    {
        var stateResult = await _runtimeStateStore.ReadCoreProcessStateAsync(cancellationToken).ConfigureAwait(false);
        if (stateResult.Value is null)
        {
            if (!string.IsNullOrWhiteSpace(stateResult.ErrorMessage))
            {
                warnings.Add($"未使用不可信的 Mihomo PID 状态：{stateResult.ErrorMessage}");
            }

            return false;
        }

        var coreValidation = await _coreManifestService.ValidateAsync(cancellationToken).ConfigureAwait(false);
        if (!coreValidation.IsValid ||
            !string.Equals(stateResult.Value.ExecutableSha256, coreValidation.ActualSha256, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                Path.GetFullPath(stateResult.Value.ExecutablePath),
                Path.GetFullPath(_appPaths.MihomoExecutablePath),
                StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("未结束记录的 PID：其路径或哈希未能与当前已验证的内置 Mihomo Core 匹配。");
            return false;
        }

        Process? process = null;
        try
        {
            process = Process.GetProcessById(stateResult.Value.ProcessId);
            if (process.HasExited)
            {
                return false;
            }

            if (!MatchesRecordedCore(process, stateResult.Value, out var mismatchReason))
            {
                warnings.Add($"未结束记录的 PID {stateResult.Value.ProcessId}：{mismatchReason}");
                return false;
            }

            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (Exception exception)
        {
            warnings.Add($"无法结束记录的 Mihomo Core：{exception.GetType().Name}。");
            return false;
        }
        finally
        {
            process?.Dispose();
        }
    }

    private static bool MatchesRecordedCore(
        Process process,
        MihomoCoreProcessState state,
        out string mismatchReason)
    {
        try
        {
            var executablePath = process.MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(executablePath) ||
                !string.Equals(
                    Path.GetFullPath(executablePath),
                    Path.GetFullPath(state.ExecutablePath),
                    StringComparison.OrdinalIgnoreCase))
            {
                mismatchReason = "可执行文件路径不匹配";
                return false;
            }

            var processStartedAt = new DateTimeOffset(process.StartTime.ToUniversalTime());
            if ((processStartedAt - state.StartedAtUtc).Duration() > ProcessStartTimeTolerance)
            {
                mismatchReason = "进程启动时间不匹配";
                return false;
            }

            mismatchReason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        {
            mismatchReason = $"无法验证进程身份（{exception.GetType().Name}）";
            return false;
        }
    }

    private async Task<bool> ConfirmShutdownConfigurationAsync(
        AppSettings settings,
        ICollection<string> warnings,
        CancellationToken cancellationToken)
    {
        IMihomoCoreManager? recoveryCoreManager = null;
        IMihomoApiClient? recoveryApiClient = null;

        try
        {
            var controllerPort = PortHelper.GetAvailableLoopbackPort();
            var secret = SecretGenerator.Generate();
            var shutdownConfig = _configBuilder.BuildShutdownConfig(settings, controllerPort, secret);
            var writeResult = await _configWriter.WriteShutdownConfigAsync(shutdownConfig, cancellationToken)
                .ConfigureAwait(false);

            recoveryCoreManager = _coreManagerFactory();
            var startResult = await recoveryCoreManager.StartAsync(writeResult.ConfigurationPath, cancellationToken)
                .ConfigureAwait(false);
            if (!startResult.Started)
            {
                warnings.Add($"无法启动 TUN 关闭配置：{startResult.ErrorMessage ?? "未知错误"}");
                return false;
            }

            recoveryApiClient = _apiClientFactory(controllerPort, secret);
            var deadline = DateTimeOffset.UtcNow + RecoveryApiTimeout;
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!recoveryCoreManager.IsRunning)
                {
                    warnings.Add("临时修复 Core 在确认 TUN 关闭前退出。");
                    return false;
                }

                try
                {
                    var version = await recoveryApiClient.GetVersionAsync(cancellationToken).ConfigureAwait(false);
                    var configs = await recoveryApiClient.GetConfigsAsync(cancellationToken).ConfigureAwait(false);
                    if (version.Meta && configs.Tun is { Enable: false })
                    {
                        return true;
                    }
                }
                catch (HttpRequestException)
                {
                    // The temporary Core may still be binding its loopback controller.
                }
                catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    // Mihomo's bounded API request timed out; continue until the recovery deadline.
                }

                await Task.Delay(RecoveryApiPollInterval, cancellationToken).ConfigureAwait(false);
            }

            warnings.Add("未能在超时前确认临时配置已关闭 TUN。");
            return false;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            warnings.Add($"生成或确认 TUN 关闭配置失败：{exception.GetType().Name}。");
            return false;
        }
        finally
        {
            if (recoveryApiClient is IDisposable disposableApiClient)
            {
                disposableApiClient.Dispose();
            }

            if (recoveryCoreManager is not null)
            {
                try
                {
                    await recoveryCoreManager.StopAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    warnings.Add($"终止临时修复 Core 失败：{exception.GetType().Name}。");
                }

                if (recoveryCoreManager is IDisposable disposableCoreManager)
                {
                    disposableCoreManager.Dispose();
                }
            }

            _runtimeStateStore.TryDeleteCoreProcessState();
            _runtimeStateStore.TryDeleteRuntimeContext();
        }
    }

    private static async Task<bool> FlushDnsAsync(ICollection<string> warnings, CancellationToken cancellationToken)
    {
        var ipconfigPath = Path.Combine(Environment.SystemDirectory, "ipconfig.exe");
        if (!File.Exists(ipconfigPath))
        {
            warnings.Add("未找到 Windows ipconfig.exe，未刷新 DNS 缓存。");
            return false;
        }

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = ipconfigPath,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        process.StartInfo.ArgumentList.Add("/flushdns");

        try
        {
            if (!process.Start())
            {
                warnings.Add("无法启动 ipconfig /flushdns。");
                return false;
            }

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(DnsFlushTimeout);
            await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
            if (process.ExitCode == 0)
            {
                return true;
            }

            warnings.Add($"ipconfig /flushdns 返回退出码 {process.ExitCode}。");
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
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
                // The short-lived command exited while enforcing the timeout.
            }

            warnings.Add("ipconfig /flushdns 超时，未确认 DNS 缓存已刷新。");
            return false;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            warnings.Add($"执行 ipconfig /flushdns 失败：{exception.GetType().Name}。");
            return false;
        }
    }
}
