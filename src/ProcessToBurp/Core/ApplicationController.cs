using System.Net;
using System.Net.Sockets;
using ProcessToBurp.Configuration;
using ProcessToBurp.Logging;
using ProcessToBurp.Mihomo;
using ProcessToBurp.Models;
using ProcessToBurp.Utilities;

namespace ProcessToBurp.Core;

/// <summary>
/// Coordinates ProcessToBurp's state machine, Mihomo lifecycle, API readiness, monitoring, rule reload, and safe shutdown.
/// </summary>
public sealed class ApplicationController : IAsyncDisposable
{
    private static readonly TimeSpan BurpConnectionTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ApiStartupTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ApiPollInterval = TimeSpan.FromMilliseconds(250);
    private readonly AppPaths _appPaths;
    private readonly IMihomoConfigBuilder _configBuilder;
    private readonly IMihomoConfigWriter _configWriter;
    private readonly IMihomoCoreManager _coreManager;
    private readonly Func<int, string, IMihomoApiClient> _apiClientFactory;
    private readonly Func<int, string, IMihomoWebSocketClient> _webSocketClientFactory;
    private readonly IRuntimeStateStore _runtimeStateStore;
    private readonly INetworkRepairService _networkRepairService;
    private readonly IMihomoLogSink? _mihomoLogSink;
    private readonly IAppLogger? _logger;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private readonly object _stateLock = new();
    private AppRunState _state = AppRunState.Stopped;
    private RuntimeSession? _session;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationController"/> class.
    /// </summary>
    /// <param name="appPaths">The user-data and bundled-artifact paths.</param>
    /// <param name="configBuilder">The typed Mihomo configuration builder.</param>
    /// <param name="configWriter">The protected Mihomo configuration writer.</param>
    /// <param name="coreManager">The Mihomo child process manager.</param>
    /// <param name="apiClientFactory">Creates one long-lived, authenticated API client per run session.</param>
    /// <param name="webSocketClientFactory">Creates independent authenticated WebSocket clients per monitoring channel.</param>
    /// <param name="logger">An optional metadata-only application logger.</param>
    /// <param name="runtimeStateStore">Persists non-secret session context for diagnostics and safe recovery.</param>
    /// <param name="networkRepairService">Performs conservative recovery for trusted ProcessToBurp residual state.</param>
    /// <param name="mihomoLogSink">Persists sanitized structured Mihomo logs without delaying UI publication.</param>
    public ApplicationController(
        AppPaths appPaths,
        IMihomoConfigBuilder configBuilder,
        IMihomoConfigWriter configWriter,
        IMihomoCoreManager coreManager,
        Func<int, string, IMihomoApiClient>? apiClientFactory = null,
        Func<int, string, IMihomoWebSocketClient>? webSocketClientFactory = null,
        IAppLogger? logger = null,
        IRuntimeStateStore? runtimeStateStore = null,
        INetworkRepairService? networkRepairService = null,
        IMihomoLogSink? mihomoLogSink = null)
    {
        _appPaths = appPaths ?? throw new ArgumentNullException(nameof(appPaths));
        _configBuilder = configBuilder ?? throw new ArgumentNullException(nameof(configBuilder));
        _configWriter = configWriter ?? throw new ArgumentNullException(nameof(configWriter));
        _coreManager = coreManager ?? throw new ArgumentNullException(nameof(coreManager));
        _apiClientFactory = apiClientFactory ?? ((port, secret) => new MihomoApiClient(_appPaths, port, secret));
        _webSocketClientFactory = webSocketClientFactory ?? ((port, secret) => new MihomoWebSocketClient(port, secret));
        _logger = logger;
        _runtimeStateStore = runtimeStateStore ?? new RuntimeStateStore(_appPaths);
        _networkRepairService = networkRepairService ?? new NetworkRepairService(
            _appPaths,
            _runtimeStateStore,
            _configBuilder,
            _configWriter);
        _mihomoLogSink = mihomoLogSink;
        _coreManager.Exited += CoreManager_Exited;
        _coreManager.OutputReceived += CoreManager_OutputReceived;
    }

    /// <summary>
    /// Gets the current ProcessToBurp run state.
    /// </summary>
    public AppRunState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    /// <summary>
    /// Occurs after ProcessToBurp changes run state.
    /// </summary>
    public event EventHandler<AppRunStateChangedEventArgs>? StateChanged;

    /// <summary>
    /// Occurs when a throttled Mihomo connection snapshot is available.
    /// </summary>
    public event EventHandler<MihomoConnectionsUpdatedEventArgs>? ConnectionsUpdated;

    /// <summary>
    /// Occurs when a throttled Mihomo traffic update is available.
    /// </summary>
    public event EventHandler<MihomoTrafficUpdatedEventArgs>? TrafficUpdated;

    /// <summary>
    /// Occurs when a sanitized batch of Mihomo logs is available.
    /// </summary>
    public event EventHandler<MihomoLogsUpdatedEventArgs>? LogsUpdated;

    /// <summary>
    /// Performs the complete start sequence through API and TUN readiness confirmation.
    /// </summary>
    /// <param name="settings">The current validated user settings.</param>
    /// <param name="rules">The selected process routing rules.</param>
    /// <param name="cancellationToken">A token that cancels the start sequence before it reaches Running.</param>
    /// <returns>The core child-process start result and any user-safe failure reason.</returns>
    public async Task<MihomoCoreStartResult> StartAsync(
        AppSettings settings,
        IReadOnlyCollection<ProcessRule> rules,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rules);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (State is not AppRunState.Stopped and not AppRunState.Faulted)
            {
                return StartFailure("当前状态不允许启动抓包。", validationResult: null);
            }

            if (_session is not null || _coreManager.IsRunning)
            {
                return StartFailure("存在未停止的 Mihomo 会话；请先执行安全停止。", validationResult: null);
            }

            SetState(AppRunState.Preparing, "正在验证 Burp、端口和运行配置。");
            await EnsureBurpAvailableAsync(settings, cancellationToken).ConfigureAwait(false);
            var controllerPort = SelectControllerPort(settings);
            var secret = SecretGenerator.Generate();
            var runningConfig = _configBuilder.BuildRunningConfig(settings, rules, controllerPort, secret);
            var writeResult = await _configWriter.WriteRunningConfigAsync(runningConfig, cancellationToken)
                .ConfigureAwait(false);

            SetState(AppRunState.StartingCore, "正在启动 Mihomo Core。");
            var startResult = await _coreManager.StartAsync(writeResult.ConfigurationPath, cancellationToken)
                .ConfigureAwait(false);
            if (!startResult.Started)
            {
                SetState(AppRunState.Faulted, startResult.ErrorMessage);
                return startResult;
            }

            var apiClient = _apiClientFactory(controllerPort, secret);
            var session = new RuntimeSession(settings, rules.ToArray(), controllerPort, secret, apiClient);
            _session = session;
            await _runtimeStateStore.WriteRuntimeContextAsync(
                new MihomoRuntimeContext
                {
                    ProcessId = startResult.ProcessId ?? throw new InvalidOperationException("Mihomo Core 未返回进程标识。"),
                    ControllerPort = controllerPort,
                    CoreVersion = startResult.Version ?? throw new InvalidOperationException("Mihomo Core 未返回已验证版本。"),
                    StartedAtUtc = DateTimeOffset.UtcNow
                },
                CancellationToken.None).ConfigureAwait(false);

            SetState(AppRunState.WaitingForApi, "正在确认 Mihomo API 和 TUN 状态。");
            var readinessError = await WaitForApiReadinessAsync(session, startResult, cancellationToken).ConfigureAwait(false);
            if (readinessError is not null)
            {
                await StopFailedStartAsync(session).ConfigureAwait(false);
                SetState(AppRunState.Faulted, readinessError);
                return StartFailure(readinessError, startResult.ValidationResult);
            }

            StartMonitoring(session);
            SetState(AppRunState.Running, "抓包正在运行。");
            _logger?.Information(nameof(ApplicationController), "Mihomo session reached API and TUN readiness.");
            return startResult;
        }
        catch (OperationCanceledException)
        {
            await StopAnyFailedStartAsync().ConfigureAwait(false);

            SetState(AppRunState.Stopped, "启动已取消。");
            throw;
        }
        catch (Exception exception)
        {
            _logger?.Error(nameof(ApplicationController), "Mihomo start orchestration failed.", exception);

            await StopAnyFailedStartAsync().ConfigureAwait(false);

            var error = $"启动抓包失败：{exception.Message}";
            SetState(AppRunState.Faulted, error);
            return StartFailure(error, validationResult: null);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Hot-reloads selected process rules while preserving the running Mihomo process and TUN adapter.
    /// </summary>
    /// <param name="settings">The updated user settings.</param>
    /// <param name="rules">The updated selected process rules.</param>
    /// <param name="cancellationToken">A token that cancels configuration write or API reload operations.</param>
    /// <returns>A task that completes after Mihomo accepts the new configuration and old connections are closed.</returns>
    public async Task ApplyRulesAsync(
        AppSettings settings,
        IReadOnlyCollection<ProcessRule> rules,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rules);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var session = GetRunningSession();
            SetState(AppRunState.ApplyingRules, "正在生成并加载进程规则。");

            var runningConfig = _configBuilder.BuildRunningConfig(
                settings,
                rules,
                session.ControllerPort,
                session.Secret);
            var writeResult = await _configWriter.WriteRunningConfigAsync(runningConfig, cancellationToken)
                .ConfigureAwait(false);
            await session.ApiClient.ReloadConfigAsync(writeResult.ConfigurationPath, cancellationToken).ConfigureAwait(false);
            await session.ApiClient.GetRulesAsync(cancellationToken).ConfigureAwait(false);
            await session.ApiClient.CloseAllConnectionsAsync(cancellationToken).ConfigureAwait(false);

            session.Settings = settings;
            session.Rules = rules.ToArray();
            SetState(AppRunState.Running, "进程规则已应用。");
        }
        catch (Exception exception)
        {
            _logger?.Error(nameof(ApplicationController), "Mihomo rule reload failed.", exception);
            SetState(AppRunState.Faulted, "应用进程规则失败。请查看日志后重试或安全停止。");
            throw;
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Closes all active Mihomo connections while keeping TUN and the managed core running.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the API request.</param>
    /// <returns>A task that completes after the controller accepts the request.</returns>
    public async Task CloseAllConnectionsAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var session = GetRunningSession();
            await session.ApiClient.CloseAllConnectionsAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Closes one active Mihomo connection while keeping TUN and the managed core running.
    /// </summary>
    /// <param name="connectionId">The connection identifier returned by Mihomo.</param>
    /// <param name="cancellationToken">A token that cancels the API request.</param>
    /// <returns>A task that completes after the controller accepts the request.</returns>
    public async Task CloseConnectionAsync(string connectionId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var session = GetRunningSession();
            await session.ApiClient.CloseConnectionAsync(connectionId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Performs bounded recovery for a stopped or faulted session without resetting global Windows network settings.
    /// </summary>
    /// <param name="settings">The current settings used to build a TUN-disabled recovery configuration.</param>
    /// <param name="flushDns">Whether to run the optional explicit DNS cache flush after the recovery core stops.</param>
    /// <param name="cancellationToken">A token that cancels cancellable repair operations.</param>
    /// <returns>The conservative repair result and non-fatal warnings.</returns>
    public async Task<NetworkRepairResult> RepairNetworkAsync(
        AppSettings settings,
        bool flushDns,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (State is not AppRunState.Stopped and not AppRunState.Faulted)
            {
                return new NetworkRepairResult(
                    recordedCoreTerminated: false,
                    shutdownConfigurationConfirmed: false,
                    dnsFlushed: false,
                    ["仅可在 Mihomo 已停止或故障状态下修复网络。"]);
            }

            if (_session is not null || _coreManager.IsRunning)
            {
                return new NetworkRepairResult(
                    recordedCoreTerminated: false,
                    shutdownConfigurationConfirmed: false,
                    dnsFlushed: false,
                    ["仍有当前会话或 Core 在运行；请先执行安全停止。"]);
            }

            SetState(AppRunState.Stopping, "正在保守修复 Mihomo 网络状态。");
            var result = await _networkRepairService.RepairAsync(settings, flushDns, cancellationToken)
                .ConfigureAwait(false);

            if (result.ShutdownConfigurationConfirmed)
            {
                SetState(
                    AppRunState.Stopped,
                    result.Warnings.Count == 0
                        ? "网络修复已完成。"
                        : "网络修复已完成，但有提示需要检查。"
                );
            }
            else
            {
                SetState(AppRunState.Faulted, "网络修复未能确认 TUN 已关闭；请检查提示后重试。");
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            SetState(AppRunState.Faulted, "网络修复已取消；请确认网络状态后重试。");
            throw;
        }
        catch (Exception exception)
        {
            _logger?.Error(nameof(ApplicationController), "Conservative network repair failed.", exception);
            SetState(AppRunState.Faulted, "网络修复失败；请检查提示后重试。");
            throw;
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Performs the safe Mihomo shutdown sequence for the active session.
    /// </summary>
    /// <param name="cancellationToken">A token passed to cancellable monitor and API operations; core termination still proceeds.</param>
    /// <returns>The safe-shutdown result with any non-fatal warnings.</returns>
    public async Task<MihomoShutdownResult> StopAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var session = _session;
            if (session is null)
            {
                SetState(AppRunState.Stopped, "没有运行中的 Mihomo 会话。");
                return new MihomoShutdownResult(tunDisabledConfirmed: false, coreStopped: !_coreManager.IsRunning, []);
            }

            SetState(AppRunState.Stopping, "正在安全关闭 TUN 和 Mihomo Core。");
            var shutdownService = new MihomoShutdownService(
                _appPaths,
                _configBuilder,
                _configWriter,
                session.ApiClient,
                _coreManager);
            var shutdownResult = await shutdownService.ShutdownAsync(
                session.Settings,
                session.ControllerPort,
                session.Secret,
                session.StopMonitorsAsync,
                cancellationToken).ConfigureAwait(false);

            session.Dispose();
            _session = null;
            SetState(AppRunState.Stopped, shutdownResult.Warnings.Count == 0
                ? "Mihomo 已安全停止。"
                : "Mihomo 已停止，但有关闭警告。"
            );
            return shutdownResult;
        }
        finally
        {
            _operationGate.Release();
        }
    }

    /// <summary>
    /// Stops the active session, releases managed dependencies, and detaches core event handlers.
    /// </summary>
    /// <returns>A task that completes after best-effort shutdown.</returns>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            await StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger?.Error(nameof(ApplicationController), "Controller disposal encountered a shutdown failure.", exception);
        }

        _coreManager.Exited -= CoreManager_Exited;
        _coreManager.OutputReceived -= CoreManager_OutputReceived;
        _operationGate.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private static MihomoCoreStartResult StartFailure(string errorMessage, MihomoCoreValidationResult? validationResult)
    {
        return new MihomoCoreStartResult(
            started: false,
            processId: null,
            version: validationResult?.Manifest?.Version,
            errorMessage,
            validationResult);
    }

    private async Task EnsureBurpAvailableAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        if (!IPAddress.TryParse(settings.BurpHost?.Trim(), out var burpAddress) || !IPAddress.IsLoopback(burpAddress))
        {
            throw new InvalidOperationException("Burp 地址必须为 IP 回环地址。");
        }

        if (settings.BurpPort is < 1 or > 65535)
        {
            throw new InvalidOperationException("Burp 端口必须在 1 到 65535 之间。");
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(BurpConnectionTimeout);
        using var tcpClient = new TcpClient(burpAddress.AddressFamily);

        try
        {
            await tcpClient.ConnectAsync(burpAddress, settings.BurpPort, timeoutSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("连接 Burp 超时。请确认本地代理正在监听。");
        }
        catch (SocketException)
        {
            throw new InvalidOperationException("无法连接 Burp。请确认本地代理地址和端口。");
        }
    }

    private static int SelectControllerPort(AppSettings settings)
    {
        if (settings.AutoSelectControllerPort)
        {
            return PortHelper.GetAvailableLoopbackPort();
        }

        var port = settings.ControllerPort
            ?? throw new InvalidOperationException("已关闭自动选择 API 端口，但未设置端口。");
        if (!PortHelper.IsLoopbackPortAvailable(port))
        {
            throw new InvalidOperationException("Mihomo API 端口不可用。");
        }

        return port;
    }

    private async Task<string?> WaitForApiReadinessAsync(
        RuntimeSession session,
        MihomoCoreStartResult startResult,
        CancellationToken cancellationToken)
    {
        var timeoutAt = DateTimeOffset.UtcNow + ApiStartupTimeout;

        while (DateTimeOffset.UtcNow < timeoutAt)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_coreManager.IsRunning)
            {
                return "Mihomo Core 在 API 就绪前退出。";
            }

            try
            {
                var version = await session.ApiClient.GetVersionAsync(cancellationToken).ConfigureAwait(false);
                if (!version.Meta)
                {
                    return "启动的核心不是 Mihomo Meta 构建。";
                }

                if (!string.IsNullOrWhiteSpace(startResult.Version) &&
                    !string.Equals(version.Version, startResult.Version, StringComparison.OrdinalIgnoreCase))
                {
                    return "运行中的 Mihomo 版本与内置核心清单不匹配。";
                }

                var configs = await session.ApiClient.GetConfigsAsync(cancellationToken).ConfigureAwait(false);
                if (configs.Tun is { Enable: true })
                {
                    return null;
                }
            }
            catch (HttpRequestException)
            {
                // The process may still be binding its loopback controller.
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // HttpClient's bounded request timeout elapsed; retry while the startup window remains open.
            }

            await Task.Delay(ApiPollInterval, cancellationToken).ConfigureAwait(false);
        }

        return "等待 Mihomo API 或 TUN 就绪超时。";
    }

    private void StartMonitoring(RuntimeSession session)
    {
        var connectionMonitor = new ConnectionMonitor(_webSocketClientFactory(session.ControllerPort, session.Secret));
        var trafficMonitor = new TrafficMonitor(_webSocketClientFactory(session.ControllerPort, session.Secret));
        var logMonitor = new LogMonitor(_webSocketClientFactory(session.ControllerPort, session.Secret), _mihomoLogSink);

        connectionMonitor.Updated += (_, args) => ConnectionsUpdated?.Invoke(this, args);
        trafficMonitor.Updated += (_, args) => TrafficUpdated?.Invoke(this, args);
        logMonitor.Updated += (_, args) => LogsUpdated?.Invoke(this, args);

        session.MonitorCancellationSource = new CancellationTokenSource();
        var monitorToken = session.MonitorCancellationSource.Token;
        session.MonitorTasks =
        [
            ObserveMonitorAsync("connections", connectionMonitor.RunAsync(() => _coreManager.IsRunning, monitorToken)),
            ObserveMonitorAsync("traffic", trafficMonitor.RunAsync(() => _coreManager.IsRunning, monitorToken)),
            ObserveMonitorAsync("logs", logMonitor.RunAsync(session.Settings.LogLevel, () => _coreManager.IsRunning, monitorToken))
        ];
    }

    private async Task ObserveMonitorAsync(string monitorName, Task monitorTask)
    {
        try
        {
            await monitorTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Session shutdown cancels each monitor deliberately.
        }
        catch (Exception exception)
        {
            _logger?.Warning(nameof(ApplicationController), $"Mihomo {monitorName} monitor stopped: {exception.GetType().Name}.");
        }
    }

    private async Task StopFailedStartAsync(RuntimeSession session)
    {
        try
        {
            var shutdownService = new MihomoShutdownService(
                _appPaths,
                _configBuilder,
                _configWriter,
                session.ApiClient,
                _coreManager);
            await shutdownService.ShutdownAsync(
                session.Settings,
                session.ControllerPort,
                session.Secret,
                session.StopMonitorsAsync,
                CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            session.Dispose();
            if (ReferenceEquals(_session, session))
            {
                _session = null;
            }
        }
    }

    private async Task StopAnyFailedStartAsync()
    {
        if (_session is not null)
        {
            await StopFailedStartAsync(_session).ConfigureAwait(false);
            return;
        }

        if (_coreManager.IsRunning)
        {
            await _coreManager.StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    private RuntimeSession GetRunningSession()
    {
        if (State != AppRunState.Running || _session is null || !_coreManager.IsRunning)
        {
            throw new InvalidOperationException("Mihomo 未处于可热加载规则的运行状态。");
        }

        return _session;
    }

    private void CoreManager_Exited(object? sender, MihomoCoreExitedEventArgs e)
    {
        if (e.WasExpected)
        {
            return;
        }

        _ = HandleUnexpectedCoreExitAsync(e);
    }

    private void CoreManager_OutputReceived(object? sender, MihomoCoreOutputEventArgs e)
    {
        if (_logger is null)
        {
            return;
        }

        _logger.Log(
            e.IsError ? AppLogLevel.Warning : AppLogLevel.Debug,
            "MihomoCore",
            $"PID={e.ProcessId}; Stream={(e.IsError ? "stderr" : "stdout")}; {e.Text}");
    }

    private async Task HandleUnexpectedCoreExitAsync(MihomoCoreExitedEventArgs exit)
    {
        if (_disposed)
        {
            return;
        }

        await _operationGate.WaitAsync().ConfigureAwait(false);

        try
        {
            if (_session is not null)
            {
                await _session.StopMonitorsAsync(CancellationToken.None).ConfigureAwait(false);
                _session.Dispose();
                _session = null;
            }

            _runtimeStateStore.TryDeleteRuntimeContext();

            var exitCode = exit.ExitCode?.ToString() ?? "未知";
            SetState(AppRunState.Faulted, $"Mihomo Core 意外退出（退出码 {exitCode}）。");
            _logger?.Error(nameof(ApplicationController), $"Mihomo core exited unexpectedly. ExitCode={exitCode}.");
        }
        finally
        {
            _operationGate.Release();
        }
    }

    private void SetState(AppRunState newState, string? message)
    {
        AppRunState previousState;

        lock (_stateLock)
        {
            previousState = _state;
            _state = newState;
        }

        if (previousState != newState || !string.IsNullOrWhiteSpace(message))
        {
            StateChanged?.Invoke(this, new AppRunStateChangedEventArgs(previousState, newState, message));
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed class RuntimeSession : IDisposable
    {
        public RuntimeSession(
            AppSettings settings,
            IReadOnlyCollection<ProcessRule> rules,
            int controllerPort,
            string secret,
            IMihomoApiClient apiClient)
        {
            Settings = settings;
            Rules = rules;
            ControllerPort = controllerPort;
            Secret = secret;
            ApiClient = apiClient;
        }

        public AppSettings Settings { get; set; }

        public IReadOnlyCollection<ProcessRule> Rules { get; set; }

        public int ControllerPort { get; }

        public string Secret { get; }

        public IMihomoApiClient ApiClient { get; }

        public CancellationTokenSource? MonitorCancellationSource { get; set; }

        public IReadOnlyList<Task> MonitorTasks { get; set; } = [];

        public async Task StopMonitorsAsync(CancellationToken cancellationToken)
        {
            MonitorCancellationSource?.Cancel();

            try
            {
                await Task.WhenAll(MonitorTasks).WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
            }
        }

        public void Dispose()
        {
            MonitorCancellationSource?.Cancel();
            MonitorCancellationSource?.Dispose();

            if (ApiClient is IDisposable disposableApiClient)
            {
                disposableApiClient.Dispose();
            }
        }
    }
}
