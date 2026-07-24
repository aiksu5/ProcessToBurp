namespace ProcessToBurp.Core;

/// <summary>
/// Represents a safe attempt to read one protected runtime-state document.
/// </summary>
/// <typeparam name="T">The expected state document type.</typeparam>
public sealed class RuntimeStateReadResult<T>
    where T : class
{
    /// <summary>
    /// Initializes a read result.
    /// </summary>
    /// <param name="value">The validated state value when available.</param>
    /// <param name="fileExists">Whether a state file existed when reading began.</param>
    /// <param name="errorMessage">A user-safe error when the file could not be trusted.</param>
    public RuntimeStateReadResult(T? value, bool fileExists, string? errorMessage)
    {
        Value = value;
        FileExists = fileExists;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Gets the validated state value, if one could be read safely.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets whether a state file existed when the read attempt started.
    /// </summary>
    public bool FileExists { get; }

    /// <summary>
    /// Gets a user-safe diagnostic when the state file was unavailable or invalid.
    /// </summary>
    public string? ErrorMessage { get; }
}
