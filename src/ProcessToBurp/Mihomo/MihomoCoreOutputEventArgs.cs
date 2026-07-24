namespace ProcessToBurp.Mihomo;

/// <summary>
/// Provides one line emitted by the Mihomo child process.
/// </summary>
public sealed class MihomoCoreOutputEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoCoreOutputEventArgs"/> class.
    /// </summary>
    /// <param name="processId">The Mihomo child process identifier.</param>
    /// <param name="text">The emitted text line.</param>
    /// <param name="isError">Whether the line originated from standard error.</param>
    public MihomoCoreOutputEventArgs(int processId, string text, bool isError)
    {
        ProcessId = processId;
        Text = text ?? throw new ArgumentNullException(nameof(text));
        IsError = isError;
    }

    /// <summary>
    /// Gets the Mihomo child process identifier.
    /// </summary>
    public int ProcessId { get; }

    /// <summary>
    /// Gets the emitted line of text.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets a value indicating whether the line originated from standard error.
    /// </summary>
    public bool IsError { get; }
}
