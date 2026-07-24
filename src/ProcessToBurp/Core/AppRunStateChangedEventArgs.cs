namespace ProcessToBurp.Core;

/// <summary>
/// Provides a ProcessToBurp state transition and an optional user-safe detail message.
/// </summary>
public sealed class AppRunStateChangedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppRunStateChangedEventArgs"/> class.
    /// </summary>
    /// <param name="previousState">The state before the transition.</param>
    /// <param name="currentState">The state after the transition.</param>
    /// <param name="message">An optional user-safe detail about the transition.</param>
    public AppRunStateChangedEventArgs(AppRunState previousState, AppRunState currentState, string? message)
    {
        PreviousState = previousState;
        CurrentState = currentState;
        Message = message;
    }

    /// <summary>
    /// Gets the state before the transition.
    /// </summary>
    public AppRunState PreviousState { get; }

    /// <summary>
    /// Gets the state after the transition.
    /// </summary>
    public AppRunState CurrentState { get; }

    /// <summary>
    /// Gets an optional user-safe detail message.
    /// </summary>
    public string? Message { get; }
}
