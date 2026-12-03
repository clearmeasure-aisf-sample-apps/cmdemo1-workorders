namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Normalizes a browser route into a low-cardinality metric tag.</summary>
public static class RumRouteNormalizer
{
    /// <summary>
    /// Strips the query string and fragment, then replaces any path segment that parses as a
    /// <see cref="Guid"/> or is all digits with <c>{id}</c>.
    /// </summary>
    public static string Normalize(string route)
    {
        var path = route.Split(['?', '#'], StringSplitOptions.None)[0];
        var normalized = string.Join('/', path.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(AnonymizeSegment));
        return normalized.Length == 0 ? "/" : path.StartsWith('/') ? $"/{normalized}" : normalized;
    }

    private static string AnonymizeSegment(string segment) =>
        IsIdLike(segment) ? "{id}" : segment;

    private static bool IsIdLike(string segment) =>
        Guid.TryParse(segment, out _) || (segment.Length > 0 && segment.All(char.IsDigit));
}
