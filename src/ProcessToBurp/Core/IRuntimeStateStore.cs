namespace ProcessToBurp.Core;

/// <summary>
/// Persists the minimal non-secret state required to identify a ProcessToBurp-managed Mihomo session.
/// </summary>
public interface IRuntimeStateStore
{
    /// <summary>
    /// Atomically records the PID and identity of a managed Mihomo child process.
    /// </summary>
    /// <param name="state">The non-secret managed-core identity.</param>
    /// <param name="cancellationToken">A token that cancels the file write before it is committed.</param>
    /// <returns>A task that completes after the protected state file is committed.</returns>
    Task WriteCoreProcessStateAsync(MihomoCoreProcessState state, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically records non-secret context for the active Mihomo session.
    /// </summary>
    /// <param name="context">The non-secret runtime context.</param>
    /// <param name="cancellationToken">A token that cancels the file write before it is committed.</param>
    /// <returns>A task that completes after the protected context file is committed.</returns>
    Task WriteRuntimeContextAsync(MihomoRuntimeContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Reads and validates the last known managed-core identity without trusting invalid state.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read operation.</param>
    /// <returns>A result containing a state object only when it was read and validated successfully.</returns>
    Task<RuntimeStateReadResult<MihomoCoreProcessState>> ReadCoreProcessStateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Best-effort removes the managed-core PID state after the owned child process exits.
    /// </summary>
    void TryDeleteCoreProcessState();

    /// <summary>
    /// Best-effort removes the non-secret session context after the managed core exits unexpectedly.
    /// </summary>
    void TryDeleteRuntimeContext();
}
