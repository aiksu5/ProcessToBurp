namespace ProcessToBurp.Models;

/// <summary>
/// Represents a currently running Windows process available for routing through Burp.
/// </summary>
public sealed class ProcessItem
{
    /// <summary>
    /// Gets the operating-system process identifier.
    /// </summary>
    public int ProcessId { get; init; }

    /// <summary>
    /// Gets the executable file name used for display and fallback name matching.
    /// </summary>
    public string ProcessName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the full executable path when Windows allows it to be read; otherwise, an empty string.
    /// </summary>
    public string ExecutablePath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the local process start time when it is available.
    /// </summary>
    public DateTime? StartTime { get; init; }

    /// <summary>
    /// Gets a value indicating whether the process currently has a main window.
    /// </summary>
    public bool HasMainWindow { get; init; }

    /// <summary>
    /// Gets a value indicating whether the executable path was read successfully.
    /// </summary>
    public bool IsAccessible { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether this process is selected for Burp routing.
    /// </summary>
    public bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets the rule matching strategy selected for this process.
    /// </summary>
    public ProcessRuleMatchType MatchType { get; set; } = ProcessRuleMatchType.Path;
}
