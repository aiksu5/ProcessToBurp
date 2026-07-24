using ProcessToBurp.Models;

namespace ProcessToBurp.Processes;

/// <summary>
/// Retrieves process information without blocking the Windows Forms UI thread.
/// </summary>
public interface IProcessManager
{
    /// <summary>
    /// Retrieves the currently running processes.
    /// </summary>
    /// <param name="onlyWindowed">Whether to return only processes with a main window.</param>
    /// <param name="cancellationToken">A token that cancels the asynchronous operation.</param>
    /// <returns>The processes available for selection.</returns>
    Task<IReadOnlyList<ProcessItem>> GetProcessesAsync(
        bool onlyWindowed,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves one currently running process.
    /// </summary>
    /// <param name="processId">The process identifier to query.</param>
    /// <param name="cancellationToken">A token that cancels the asynchronous operation.</param>
    /// <returns>The process when it is still running; otherwise, <see langword="null"/>.</returns>
    Task<ProcessItem?> GetProcessAsync(
        int processId,
        CancellationToken cancellationToken);
}
