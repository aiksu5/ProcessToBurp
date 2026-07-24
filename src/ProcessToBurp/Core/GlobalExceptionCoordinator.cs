using System.Threading;
using ProcessToBurp.Logging;

namespace ProcessToBurp.Core;

/// <summary>
/// Coordinates global exception reporting with a best-effort safe Mihomo shutdown.
/// </summary>
internal sealed class GlobalExceptionCoordinator : IDisposable
{
    private readonly Form _mainForm;
    private readonly ApplicationController _applicationController;
    private readonly IAppLogger _logger;
    private int _shutdownRequested;
    private bool _registered;
    private bool _disposed;

    /// <summary>
    /// Initializes a global exception coordinator for one ProcessToBurp application lifetime.
    /// </summary>
    /// <param name="mainForm">The primary form used to marshal user-safe notification and exit to the UI thread.</param>
    /// <param name="applicationController">The controller that owns the active Mihomo session.</param>
    /// <param name="logger">The sanitized application logger.</param>
    public GlobalExceptionCoordinator(
        Form mainForm,
        ApplicationController applicationController,
        IAppLogger logger)
    {
        _mainForm = mainForm ?? throw new ArgumentNullException(nameof(mainForm));
        _applicationController = applicationController ?? throw new ArgumentNullException(nameof(applicationController));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Registers all supported application-wide exception sources exactly once.
    /// </summary>
    public void Register()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_registered)
        {
            return;
        }

        Application.ThreadException += Application_ThreadException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        _registered = true;
    }

    /// <summary>
    /// Logs an exception escaping the WinForms message loop. The caller remains responsible for its final shutdown path.
    /// </summary>
    /// <param name="exception">The exception that escaped the message loop.</param>
    public void ReportRunLoopException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        _logger.Critical(nameof(GlobalExceptionCoordinator), "WinForms message loop terminated unexpectedly.", exception);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_registered)
        {
            Application.ThreadException -= Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException -= CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException -= TaskScheduler_UnobservedTaskException;
            _registered = false;
        }

        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
    {
        _logger.Critical(nameof(GlobalExceptionCoordinator), "Unhandled exception reached the UI thread.", e.Exception);
        BeginEmergencyShutdown(showUserMessage: true);
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception;
        _logger.Critical(
            nameof(GlobalExceptionCoordinator),
            e.IsTerminating
                ? "Unhandled exception reached the terminating AppDomain."
                : "Unhandled exception reached the AppDomain.",
            exception);
        BeginEmergencyShutdown(showUserMessage: false);
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.Critical(nameof(GlobalExceptionCoordinator), "An unobserved background task exception was detected.", e.Exception);
        e.SetObserved();
        BeginEmergencyShutdown(showUserMessage: true);
    }

    private void BeginEmergencyShutdown(bool showUserMessage)
    {
        if (_disposed || Interlocked.Exchange(ref _shutdownRequested, 1) != 0)
        {
            return;
        }

        _ = ShutdownAndExitAsync(showUserMessage);
    }

    private async Task ShutdownAndExitAsync(bool showUserMessage)
    {
        try
        {
            await _applicationController.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.Critical(nameof(GlobalExceptionCoordinator), "Best-effort emergency Mihomo shutdown failed.", exception);
        }
        finally
        {
            PostExitToUi(showUserMessage);
        }
    }

    private void PostExitToUi(bool showUserMessage)
    {
        if (_mainForm.IsDisposed || !_mainForm.IsHandleCreated)
        {
            return;
        }

        try
        {
            _mainForm.BeginInvoke(() =>
            {
                if (showUserMessage && !_mainForm.IsDisposed)
                {
                    MessageBox.Show(
                        _mainForm,
                        "程序发生未处理错误，已尝试安全停止 Mihomo。请重新启动后检查日志。",
                        "ProcessToBurp",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }

                Application.Exit();
            });
        }
        catch (InvalidOperationException)
        {
            // The application can be terminating between the handle check and BeginInvoke.
        }
    }
}
