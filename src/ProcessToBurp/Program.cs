using ProcessToBurp.Configuration;
using ProcessToBurp.Core;
using ProcessToBurp.Logging;
using ProcessToBurp.Mihomo;
using ProcessToBurp.Processes;
using ProcessToBurp.UI;

namespace ProcessToBurp;

internal static class Program
{
    [STAThread]
    private static async Task Main()
    {
        ApplicationConfiguration.Initialize();

        var appPaths = new AppPaths();
        var logger = new AppLogger(appPaths);
        var runtimeStateStore = new RuntimeStateStore(appPaths);
        var configBuilder = new MihomoConfigBuilder();
        var configWriter = new MihomoConfigWriter(appPaths);
        var coreManager = new MihomoCoreManager(appPaths, runtimeStateStore: runtimeStateStore);
        var mihomoLogWriter = new MihomoLogFileWriter(appPaths);
        var applicationController = new ApplicationController(
            appPaths,
            configBuilder,
            configWriter,
            coreManager,
            logger: logger,
            runtimeStateStore: runtimeStateStore,
            mihomoLogSink: mihomoLogWriter);
        MainForm? mainForm = null;
        GlobalExceptionCoordinator? exceptionCoordinator = null;

        try
        {
            mainForm = new MainForm(
                appPaths,
                new ProcessManager(),
                new ProcessSelectionService(),
                new ProcessIconProvider(),
                applicationController);
            exceptionCoordinator = new GlobalExceptionCoordinator(mainForm, applicationController, logger);
            exceptionCoordinator.Register();
            Application.Run(mainForm);
        }
        catch (Exception exception)
        {
            exceptionCoordinator?.ReportRunLoopException(exception);
        }
        finally
        {
            exceptionCoordinator?.Dispose();
            mainForm?.Dispose();

            try
            {
                await applicationController.DisposeAsync();
            }
            finally
            {
                coreManager.Dispose();
                configWriter.Dispose();
                try
                {
                    await mihomoLogWriter.DisposeAsync();
                }
                finally
                {
                    await logger.DisposeAsync();
                }
            }
        }
    }
}
