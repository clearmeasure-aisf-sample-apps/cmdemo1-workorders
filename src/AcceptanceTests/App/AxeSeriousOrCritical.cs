using Deque.AxeCore.Commons;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Collects serious/critical axe violations into a failures list; shared by the per-route
/// scans (<see cref="AccessibilityAxeTests"/>) and the flag-surface scans
/// (<see cref="AccessibilityAxeFlagSurfaceTests"/>).
/// </summary>
public static class AxeSeriousOrCritical
{
    /// <summary>Appends every serious/critical violation of <paramref name="result"/> to <paramref name="failures"/>.</summary>
    public static void Collect(AxeResult result, string theme, string url, List<string> failures)
    {
        if (result.Violations == null)
        {
            return;
        }

        foreach (var violation in result.Violations)
        {
            AppendIfSeriousOrCritical(violation, theme, url, failures);
        }
    }

    private static void AppendIfSeriousOrCritical(
        AxeResultItem violation,
        string theme,
        string url,
        List<string> failures)
    {
        var impact = violation.Impact ?? string.Empty;
        if (!impact.Equals("serious", StringComparison.OrdinalIgnoreCase)
            && !impact.Equals("critical", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var nodes = violation.Nodes;
        if (nodes == null || !nodes.Any())
        {
            failures.Add($"{theme} {url} {violation.Id} {impact}");
            return;
        }

        foreach (var node in nodes)
        {
            var target = node.Target == null ? string.Empty : string.Join(" ", node.Target);
            failures.Add($"{theme} {url} {violation.Id} {impact} {target}");
        }
    }
}
