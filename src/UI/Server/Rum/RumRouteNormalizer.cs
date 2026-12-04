namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Normalizes a browser route into a low-cardinality metric tag.</summary>
public static class RumRouteNormalizer
{
    /// <summary>
    /// Strips the query string and fragment, then replaces any path segment that parses as a
    /// <see cref="Guid"/> or is all digits with <c>{id}</c>. Empty and "/" both normalize to "/".
    /// </summary>
    public static string Normalize(string route) =>
        "/" + string.Join('/', StripQuery(route).Split('/', StringSplitOptions.RemoveEmptyEntries).Select(AnonymizeSegment));

    /// <summary>Returns the route with any query string or fragment removed.</summary>
    private static string StripQuery(string route) =>
        route.Split(['?', '#'], StringSplitOptions.None)[0];

    /// <summary>Replaces an id-like segment with <c>{id}</c>, otherwise returns it unchanged.</summary>
    private static string AnonymizeSegment(string segment) =>
        IsIdLike(segment) ? "{id}" : segment;

    /// <summary>True when <paramref name="segment"/> parses as a <see cref="Guid"/> or is all digits.</summary>
    private static bool IsIdLike(string segment) =>
        Guid.TryParse(segment, out _) || segment.All(char.IsDigit);
}
