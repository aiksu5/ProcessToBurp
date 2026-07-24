using ProcessToBurp.Core;
using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Safely shuts down Mihomo without issuing global Windows networking reset commands.
/// </summary>
public sealed class MihomoShutdownService : IMihomoShutdownService
{
    private static readonly TimeSpan TunDisableTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan TunDisablePollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan CoreDrainDelay = TimeSpan.FromMilliseconds(750);
    private readonly AppPaths _appPaths;
    private readonly IMihomoConfigBuilder _configBuilder;
    private readonly IMihomoConfigWriter _configWriter;
    private readonly IMihomoApiClient _apiClient;
    private readonly IMihomoCoreManager _coreManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoShutdownService"/> class.
    /// </summary>
    /// <param name="appPaths">The runtime paths whose process-state files are cleaned after shutdown.</param>
    /// <param name="configBuilder">The builder for the TUN-disabled configuration.</param>
    /// <param name="configWriter">The protected configuration writer.</param>
    /// <param name="apiClient">The authenticated local Mihomo API client.</param>
    /// <param name="coreManager">The managed Mihomo child-process controller.</param>
    public MihomoShutdownService(
        AppPaths appPaths,
        IMihomoConfigBuilder configBuilder,
        IMihomoConfigWriter configWriter,
        IMihomoApiClient apiClient,
        IMihomoCoreManager coreManager)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _configBuilder = configBuilder ?? throw new ArgumentNullException(nameof(configBuilder));
        _configWriter = configWriter ?? throw new ArgumentNullException(nameof(configWriter));
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
        _coreManager = coreManager ?? throw new ArgumentNullException(nameof(coreManager));
    }

    /// <inheritdoc />
    public async Task<MihomoShutdownResult> ShutdownAsync(
        AppSettings settings,
        int controllerPort,
        string secret,
        Func<CancellationToken, Task>? stopMonitorsAsync,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var warnings = new List<string>();
        var tunDisabledConfirmed = false;

        if (stopMonitorsAsync is not null)
        {
            try
            {
                await stopMonitorsAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                warnings.Add("停止实时监控时已取消；将继续关闭核心。");
            }
            catch (Exception exception)
            {
                warnings.Add($"停止实时监控失败：{exception.GetType().Name}。将继续关闭核心。");
            }
        }

        try
        {
            var shutdownConfig = _configBuilder.BuildShutdownConfig(settings, controllerPort, secret);
            var writeResult = await _configWriter.WriteShutdownConfigAsync(shutdownConfig, cancellationToken)
                .ConfigureAwait(false);
            await _apiClient.ReloadConfigAsync(writeResult.ConfigurationPath, cancellationToken).ConfigureAwait(false);
            tunDisabledConfirmed = await WaitForTunDisabledAsync(cancellationToken).ConfigureAwait(false);

            if (!tunDisabledConfirmed)
            {
                warnings.Add("未能在超时前确认 TUN 已关闭；将终止核心以停止接管网络。");
            }
        }
        catch (OperationCanceledException)
        {
            warnings.Add("关闭 TUN 的 API 操作已取消；将终止核心以停止接管网络。");
        }
        catch (Exception exception)
        {
            warnings.Add($"无法加载停机配置：{exception.GetType().Name}。将终止核心以停止接管网络。");
        }

        try
        {
            await Task.Delay(CoreDrainDelay, CancellationToken.None).ConfigureAwait(false);
            await _apiClient.CloseAllConnectionsAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            warnings.Add($"关闭活动连接失败：{exception.GetType().Name}。将继续终止核心。");
        }
        finally
        {
            try
            {
                await _coreManager.StopAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                warnings.Add($"终止 Mihomo 核心失败：{exception.GetType().Name}。");
            }
        }

        DeleteRuntimeStateFiles(warnings);
        return new MihomoShutdownResult(tunDisabledConfirmed, !_coreManager.IsRunning, warnings);
    }

    private async Task<bool> WaitForTunDisabledAsync(CancellationToken cancellationToken)
    {
        var timeoutAt = DateTimeOffset.UtcNow + TunDisableTimeout;

        while (DateTimeOffset.UtcNow < timeoutAt)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_coreManager.IsRunning)
            {
                return false;
            }

            var configs = await _apiClient.GetConfigsAsync(cancellationToken).ConfigureAwait(false);
            if (configs.Tun is { Enable: false })
            {
                return true;
            }

            await Task.Delay(TunDisablePollInterval, cancellationToken).ConfigureAwait(false);
        }

        return false;
    }

    private void DeleteRuntimeStateFiles(ICollection<string> warnings)
    {
        foreach (var stateFilePath in new[] { _appPaths.CoreProcessStateFilePath, _appPaths.RuntimeContextFilePath })
        {
            try
            {
                if (File.Exists(stateFilePath))
                {
                    File.Delete(stateFilePath);
                }
            }
            catch (IOException exception)
            {
                warnings.Add($"无法清理运行状态文件：{exception.GetType().Name}。");
            }
            catch (UnauthorizedAccessException exception)
            {
                warnings.Add($"无法清理运行状态文件：{exception.GetType().Name}。");
            }
        }
    }
}
