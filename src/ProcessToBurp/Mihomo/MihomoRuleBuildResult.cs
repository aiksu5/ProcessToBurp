namespace ProcessToBurp.Mihomo;

/// <summary>
/// Contains generated Mihomo rules and warnings about rules that were narrowed, downgraded, or omitted.
/// </summary>
public sealed class MihomoRuleBuildResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MihomoRuleBuildResult"/> class.
    /// </summary>
    /// <param name="rules">The generated Mihomo rules in evaluation order.</param>
    /// <param name="warnings">Non-fatal warnings relevant to the generated rules.</param>
    public MihomoRuleBuildResult(IEnumerable<string> rules, IEnumerable<string> warnings)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(warnings);

        Rules = rules.ToArray();
        Warnings = warnings.ToArray();
    }

    /// <summary>
    /// Gets generated Mihomo rules in evaluation order.
    /// </summary>
    public IReadOnlyList<string> Rules { get; }

    /// <summary>
    /// Gets non-fatal warnings produced during rule normalization.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }
}
