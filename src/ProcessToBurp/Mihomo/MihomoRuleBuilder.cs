using ProcessToBurp.Models;

namespace ProcessToBurp.Mihomo;

/// <summary>
/// Generates deterministic, loop-safe Mihomo process rules for Burp routing.
/// </summary>
public sealed class MihomoRuleBuilder : IMihomoRuleBuilder
{
    private const string BurpProxyName = "BURP";
    private const string DirectProxyName = "DIRECT";
    private const string RejectProxyName = "REJECT";
    private const string ApplicationProcessName = "ProcessToBurp.exe";
    private const string MihomoProcessName = "mihomo.exe";

    /// <inheritdoc />
    public MihomoRuleBuildResult Build(
        IReadOnlyCollection<ProcessRule> selectedProcessRules,
        UdpPolicy udpPolicy,
        IReadOnlyCollection<ProcessRule>? burpDirectRules = null)
    {
        ArgumentNullException.ThrowIfNull(selectedProcessRules);

        var warnings = new List<string>();
        var selectedMatchers = ResolveMatchers(selectedProcessRules, warnings, "选中进程");
        var burpMatchers = ResolveMatchers(burpDirectRules ?? [], warnings, "Burp 排除进程");
        var rules = new List<string>();
        var directRules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddDistinctRule(rules, directRules, BuildNameRule(ApplicationProcessName, DirectProxyName));
        AddDistinctRule(rules, directRules, BuildNameRule(MihomoProcessName, DirectProxyName));

        foreach (var matcher in burpMatchers)
        {
            AddDistinctRule(rules, directRules, $"{matcher.Expression},{DirectProxyName}");
        }

        if (udpPolicy == UdpPolicy.Direct)
        {
            rules.Add($"NETWORK,udp,{DirectProxyName}");
        }

        foreach (var matcher in selectedMatchers)
        {
            if (udpPolicy == UdpPolicy.RejectForSelectedProcesses)
            {
                rules.Add($"AND,(({matcher.Expression}),(NETWORK,udp)),{RejectProxyName}");
                rules.Add($"AND,(({matcher.Expression}),(NETWORK,tcp)),{BurpProxyName}");
            }
            else
            {
                rules.Add($"{matcher.Expression},{BurpProxyName}");
            }
        }

        rules.Add($"MATCH,{DirectProxyName}");
        return new MihomoRuleBuildResult(rules, warnings);
    }

    private static IReadOnlyList<ResolvedProcessMatcher> ResolveMatchers(
        IEnumerable<ProcessRule> rules,
        ICollection<string> warnings,
        string sourceDescription)
    {
        var resolvedMatchers = new List<ResolvedProcessMatcher>();
        var seenExpressions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rule in rules.Where(rule => rule.Enabled))
        {
            var matcher = ResolveMatcher(rule, warnings, sourceDescription);
            if (matcher is not null && seenExpressions.Add(matcher.Expression))
            {
                resolvedMatchers.Add(matcher);
            }
        }

        return resolvedMatchers;
    }

    private static ResolvedProcessMatcher? ResolveMatcher(
        ProcessRule rule,
        ICollection<string> warnings,
        string sourceDescription)
    {
        if (rule.MatchType == ProcessRuleMatchType.Path)
        {
            var normalizedPath = NormalizeExecutablePath(rule.ExecutablePath);
            if (normalizedPath is null)
            {
                return ResolveNameMatcher(rule.ProcessName, warnings, sourceDescription, "完整路径为空或无效，已改用名称匹配。");
            }

            if (!Path.GetExtension(normalizedPath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"{sourceDescription}“{DescribeRule(rule)}”不是 .exe 路径，已跳过。");
                return null;
            }

            if (ContainsRuleDelimiter(normalizedPath))
            {
                return ResolveNameMatcher(rule.ProcessName, warnings, sourceDescription, "完整路径包含 Mihomo 规则分隔字符，已改用名称匹配。");
            }

            return new ResolvedProcessMatcher($"PROCESS-PATH,{normalizedPath}");
        }

        return ResolveNameMatcher(rule.ProcessName, warnings, sourceDescription, null);
    }

    private static ResolvedProcessMatcher? ResolveNameMatcher(
        string processName,
        ICollection<string> warnings,
        string sourceDescription,
        string? downgradeReason)
    {
        var normalizedName = NormalizeProcessName(processName);
        if (normalizedName is null)
        {
            warnings.Add($"{sourceDescription}缺少可用的进程名称，已跳过。{downgradeReason}");
            return null;
        }

        if (downgradeReason is not null)
        {
            warnings.Add($"{sourceDescription}“{normalizedName}”：{downgradeReason}名称匹配可能影响同名程序。");
        }

        return new ResolvedProcessMatcher(BuildNameRule(normalizedName, string.Empty).TrimEnd(','));
    }

    private static string BuildNameRule(string processName, string proxyName)
    {
        return string.IsNullOrEmpty(proxyName)
            ? $"PROCESS-NAME,{processName}"
            : $"PROCESS-NAME,{processName},{proxyName}";
    }

    private static void AddDistinctRule(ICollection<string> rules, ISet<string> knownRules, string rule)
    {
        if (knownRules.Add(rule))
        {
            rules.Add(rule);
        }
    }

    private static string? NormalizeExecutablePath(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return null;
        }

        var trimmedPath = executablePath.Trim().Replace('/', '\\');

        try
        {
            return Path.GetFullPath(trimmedPath);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (PathTooLongException)
        {
            return null;
        }
    }

    private static string? NormalizeProcessName(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return null;
        }

        var normalizedName = processName.Trim();
        if (ContainsRuleDelimiter(normalizedName) || normalizedName.Contains('\\') || normalizedName.Contains('/'))
        {
            return null;
        }

        return normalizedName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? normalizedName
            : $"{normalizedName}.exe";
    }

    private static bool ContainsRuleDelimiter(string value)
    {
        return value.Contains(',') || value.Contains('\r') || value.Contains('\n');
    }

    private static string DescribeRule(ProcessRule rule)
    {
        return string.IsNullOrWhiteSpace(rule.ExecutablePath)
            ? rule.ProcessName
            : rule.ExecutablePath;
    }

    private sealed class ResolvedProcessMatcher
    {
        public ResolvedProcessMatcher(string expression)
        {
            Expression = expression;
        }

        public string Expression { get; }
    }
}
