using ProcessToBurp.Models;

namespace ProcessToBurp.Processes;

/// <summary>
/// Restores selected process state from saved rules and produces deduplicated rules from current selections.
/// </summary>
public sealed class ProcessSelectionService
{
    /// <summary>
    /// Restores the selected and matching state for currently running processes.
    /// </summary>
    /// <param name="processes">The current process list to update.</param>
    /// <param name="savedRules">The enabled persisted rules to apply.</param>
    public void RestoreSelections(
        IEnumerable<ProcessItem> processes,
        IEnumerable<ProcessRule> savedRules)
    {
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(savedRules);

        var rules = savedRules.Where(rule => rule.Enabled).ToArray();

        foreach (var process in processes)
        {
            process.IsSelected = false;

            var pathRule = rules.FirstOrDefault(rule =>
                rule.MatchType == ProcessRuleMatchType.Path &&
                PathsMatch(rule.ExecutablePath, process.ExecutablePath));
            if (pathRule is not null)
            {
                process.IsSelected = true;
                process.MatchType = ProcessRuleMatchType.Path;
                continue;
            }

            var nameRule = rules.FirstOrDefault(rule =>
                rule.MatchType == ProcessRuleMatchType.Name &&
                string.Equals(rule.ProcessName, process.ProcessName, StringComparison.OrdinalIgnoreCase));
            if (nameRule is not null)
            {
                process.IsSelected = true;
                process.MatchType = ProcessRuleMatchType.Name;
            }
        }
    }

    /// <summary>
    /// Creates enabled, deduplicated persistence rules from selected current processes.
    /// </summary>
    /// <param name="processes">The current process list.</param>
    /// <returns>The selected process rules ready for persistence or Mihomo configuration generation.</returns>
    public IReadOnlyList<ProcessRule> CreateRules(IEnumerable<ProcessItem> processes)
    {
        ArgumentNullException.ThrowIfNull(processes);

        return processes
            .Where(process => process.IsSelected && !string.IsNullOrWhiteSpace(process.ProcessName))
            .Select(CreateRule)
            .GroupBy(
                rule => rule.MatchType == ProcessRuleMatchType.Path
                    ? $"P:{NormalizePath(rule.ExecutablePath)}"
                    : $"N:{rule.ProcessName}",
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }

    private static ProcessRule CreateRule(ProcessItem process)
    {
        var usePath = process.MatchType == ProcessRuleMatchType.Path &&
            !string.IsNullOrWhiteSpace(process.ExecutablePath);

        return new ProcessRule
        {
            ProcessName = process.ProcessName,
            ExecutablePath = usePath ? NormalizePath(process.ExecutablePath) : string.Empty,
            MatchType = usePath ? ProcessRuleMatchType.Path : ProcessRuleMatchType.Name,
            Enabled = true
        };
    }

    private static bool PathsMatch(string left, string right)
    {
        return !string.IsNullOrWhiteSpace(left) &&
            !string.IsNullOrWhiteSpace(right) &&
            string.Equals(NormalizePath(left), NormalizePath(right), StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string path)
    {
        var trimmedPath = path.Trim().Replace('/', '\\');

        try
        {
            return Path.GetFullPath(trimmedPath);
        }
        catch (ArgumentException)
        {
            return trimmedPath;
        }
        catch (NotSupportedException)
        {
            return trimmedPath;
        }
    }
}
