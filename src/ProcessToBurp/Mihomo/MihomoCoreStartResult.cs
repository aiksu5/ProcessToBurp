using ProcessToBurp.Mihomo.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Describes the result of creating the Mihomo child process before API readiness is verified.
/// </summary>
public sealed class MihomoCoreStartResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoCoreStartResult"/> class.
    /// </summary>
    /// <param name="started">Whether the child process started and remained alive through the immediate-exit window.</param>
    /// <param name="processId">The process identifier when the core started.</param>
    /// <param name="version">The validated bundled Mihomo version when available.</param>
    /// <param name="errorMessage">A user-safe start failure reason when the core did not start.</param>
    /// <param name="validationResult">The binary validation result used before launch.</param>
    public MihomoCoreStartResult(
        bool started,
        int? processId,
        string? version,
        string? errorMessage,
        MihomoCoreValidationResult? validationResult)
    {
        Started = started;
        ProcessId = processId;
        Version = version;
        ErrorMessage = errorMessage;
        ValidationResult = validationResult;
    }

    /// <summary>
    /// Gets a value indicating whether the child process started and did not immediately exit.
    /// </summary>
    public bool Started { get; }

    /// <summary>
    /// Gets the child process identifier when started.
    /// </summary>
    public int? ProcessId { get; }

    /// <summary>
    /// Gets the bundled Mihomo version when validation succeeded.
    /// </summary>
    public string? Version { get; }

    /// <summary>
    /// Gets a user-safe failure reason when the core did not start.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Gets the result of bundled core validation when validation was attempted.
    /// </summary>
    public MihomoCoreValidationResult? ValidationResult { get; }
}
