namespace ProcessToBurp.Models;

/// <summary>
/// Represents a persisted rule that directs a selected process to Burp through Mihomo.
/// </summary>
public sealed class ProcessRule
{
    /// <summary>
    /// Gets the stable identifier used to distinguish this rule from other saved rules.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Gets the executable file name used for name matching and display.
    /// </summary>
    public string ProcessName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the full executable path used for path matching when it is readable and safe.
    /// </summary>
    public string ExecutablePath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the matching strategy to use for this process.
    /// </summary>
    public ProcessRuleMatchType MatchType { get; init; } = ProcessRuleMatchType.Path;

    /// <summary>
    /// Gets or sets a value indicating whether the rule participates in generated Mihomo rules.
    /// </summary>
    public bool Enabled { get; set; } = true;
}
