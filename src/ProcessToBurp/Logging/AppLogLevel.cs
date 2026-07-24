namespace ProcessToBurp.Logging;

/// <summary>
/// Specifies the severity assigned to an application log entry.
/// </summary>
public enum AppLogLevel
{
    /// <summary>
    /// Detailed diagnostic information that is normally disabled in production.
    /// </summary>
    Trace,

    /// <summary>
    /// Information useful for troubleshooting application behavior.
    /// </summary>
    Debug,

    /// <summary>
    /// A normal application lifecycle or operational event.
    /// </summary>
    Information,

    /// <summary>
    /// An unexpected condition from which the application can continue.
    /// </summary>
    Warning,

    /// <summary>
    /// A failed operation that should be investigated.
    /// </summary>
    Error,

    /// <summary>
    /// A failure that can prevent the application from continuing safely.
    /// </summary>
    Critical
}
