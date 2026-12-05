namespace ClearMeasure.Bootcamp.DataAccess.Teeing;

/// <summary>
/// Pure comparison between the control and candidate status-count results for teeing: reports the
/// keys whose counts disagree, ordered for stable logging.
/// </summary>
public static class TeeComparison
{
    /// <summary>Keys present on either side whose values differ, ordinal order.</summary>
    public static IReadOnlyList<string> MismatchedKeys(
        IReadOnlyDictionary<string, int> control,
        IReadOnlyDictionary<string, int> candidate)
        => control.Keys
            .Union(candidate.Keys)
            .Where(key => control.GetValueOrDefault(key, -1) != candidate.GetValueOrDefault(key, -1))
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToList();
}
