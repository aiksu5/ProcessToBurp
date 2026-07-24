using System.ComponentModel;
using System.Diagnostics;
using ProcessToBurp.Logging;
using ProcessToBurp.Models;

namespace ProcessToBurp.Processes;

/// <summary>
/// Retrieves running Windows processes on a worker thread and tolerates per-process access failures.
/// </summary>
public sealed class ProcessManager : IProcessManager
{
    private readonly ProcessInfoReader _processInfoReader;
    private readonly IAppLogger? _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessManager"/> class.
    /// </summary>
    /// <param name="processInfoReader">The reader used to extract safe process metadata.</param>
    /// <param name="logger">An optional logger used to record isolated per-process read failures.</param>
    public ProcessManager(ProcessInfoReader? processInfoReader = null, IAppLogger? logger = null)
    {
        _processInfoReader = processInfoReader ?? new ProcessInfoReader();
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<ProcessItem>> GetProcessesAsync(
        bool onlyWindowed,
        CancellationToken cancellationToken)
    {
        return Task.Run(
            () => GetProcesses(onlyWindowed, cancellationToken),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<ProcessItem?> GetProcessAsync(int processId, CancellationToken cancellationToken)
    {
        return Task.Run(
            () => GetProcess(processId, cancellationToken),
            cancellationToken);
    }

    private IReadOnlyList<ProcessItem> GetProcesses(bool onlyWindowed, CancellationToken cancellationToken)
    {
        var items = new List<ProcessItem>();
        var processes = Process.GetProcesses();

        try
        {
            foreach (var process in processes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var item = _processInfoReader.Read(process);
                    if (item is not null && (!onlyWindowed || item.HasMainWindow))
                    {
                        items.Add(item);
                    }
                }
                catch (Exception exception) when (
                    exception is not OperationCanceledException &&
                    exception is not OutOfMemoryException &&
                    exception is not AccessViolationException)
                {
                    _logger?.Warning(
                        nameof(ProcessManager),
                        $"Skipping process because its metadata could not be read. PID={SafeGetProcessId(process)}; Error={exception.GetType().Name}.");
                }
            }
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }

        return items
            .OrderBy(item => item.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.ProcessId)
            .ToArray();
    }

    private ProcessItem? GetProcess(int processId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var process = Process.GetProcessById(processId);
            try
            {
                return _processInfoReader.Read(process);
            }
            catch (Exception exception) when (
                exception is not OperationCanceledException &&
                exception is not OutOfMemoryException &&
                exception is not AccessViolationException)
            {
                _logger?.Warning(
                    nameof(ProcessManager),
                    $"Unable to read process metadata. PID={processId}; Error={exception.GetType().Name}.");
                return null;
            }
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static string SafeGetProcessId(Process process)
    {
        try
        {
            return process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (InvalidOperationException)
        {
            return "unknown";
        }
        catch (Win32Exception)
        {
            return "unknown";
        }
    }
}
