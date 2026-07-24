using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Builds ordered Mihomo rule expressions for selected Windows processes.
/// </summary>
public interface IMihomoRuleBuilder
{
    /// <summary>
    /// Builds rules that protect ProcessToBurp and Mihomo from proxy loops before routing selected processes to Burp.
    /// </summary>
    /// <param name="selectedProcessRules">The enabled process rules selected for Burp routing.</param>
    /// <param name="udpPolicy">The desired UDP handling policy.</param>
    /// <param name="burpDirectRules">Optional exact rules that identify the Burp host process and keep it direct.</param>
    /// <returns>The ordered Mihomo rules and any non-fatal generation warnings.</returns>
    MihomoRuleBuildResult Build(
        IReadOnlyCollection<ProcessRule> selectedProcessRules,
        UdpPolicy udpPolicy,
        IReadOnlyCollection<ProcessRule>? burpDirectRules = null);
}
