namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// One runtime problem observed by <see cref="ExplorationCrawler"/> while crawling.
/// </summary>
/// <param name="Url">Path of the page where the problem was observed.</param>
/// <param name="Kind">Category: Server5xx, ConsoleError, PageError, BlazorErrorUi or Navigation.</param>
/// <param name="Detail">Short description of the problem.</param>
internal sealed record ExplorationIssue(string Url, string Kind, string Detail)
{
    /// <summary>Single-line rendering for assertion messages.</summary>
    public string ToLine() => $"{Url} [{Kind}] {Detail}";
}
