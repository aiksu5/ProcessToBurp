namespace ProcessToBurp.Models;

/// <summary>
/// Specifies how Mihomo should identify a selected Windows process.
/// </summary>
public enum ProcessRuleMatchType
{
    /// <summary>
    /// Match the process by its normalized executable path.
    /// </summary>
    Path,

    /// <summary>
    /// Match the process by its executable file name when its path is unavailable.
    /// </summary>
    Name
}
