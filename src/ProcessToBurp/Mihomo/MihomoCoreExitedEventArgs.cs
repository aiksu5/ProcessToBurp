namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides the exit state of the managed Mihomo child process.
/// </summary>
public sealed class MihomoCoreExitedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoCoreExitedEventArgs"/> class.
    /// </summary>
    /// <param name="processId">The terminated Mihomo process identifier.</param>
    /// <param name="exitCode">The process exit code when available.</param>
    /// <param name="wasExpected">Whether the ProcessToBurp shutdown flow initiated the exit.</param>
    public MihomoCoreExitedEventArgs(int processId, int? exitCode, bool wasExpected)
    {
        ProcessId = processId;
        ExitCode = exitCode;
        WasExpected = wasExpected;
    }

    /// <summary>
    /// Gets the terminated Mihomo process identifier.
    /// </summary>
    public int ProcessId { get; }

    /// <summary>
    /// Gets the process exit code when Windows made it available.
    /// </summary>
    public int? ExitCode { get; }

    /// <summary>
    /// Gets a value indicating whether ProcessToBurp initiated this exit.
    /// </summary>
    public bool WasExpected { get; }
}
