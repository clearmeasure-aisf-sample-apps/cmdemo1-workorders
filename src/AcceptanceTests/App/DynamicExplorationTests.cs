namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Dynamic exploration: a breadth-first Playwright crawl of the signed-in app that fails on runtime
/// errors (5xx responses, console errors, unhandled page errors, visible blazor-error-ui) that no
/// scripted test looks for. See docs/verification/dynamic-exploration.md.
/// </summary>
[TestFixture]
public class DynamicExplorationTests : AppAcceptanceTestBase
{
    /// <summary>Crawls the app as the current user and expects no runtime issues and at least 5 reachable pages.</summary>
    [Test]
    public async Task Crawl_AsLoggedInUser_Should_FindNoRuntimeErrors()
    {
        await LoginAsCurrentUser();

        var crawler = new ExplorationCrawler(Page, ServerFixture.ApplicationBaseUrl);
        var visited = await crawler.CrawlAsync();

        await TestContext.Out.WriteLineAsync($"Dynamic exploration: visited {visited} pages, found {crawler.FoundIssues.Count} issues.");
        crawler.FoundIssues.ShouldBeEmpty(string.Join(Environment.NewLine, crawler.FoundIssues.Select(i => i.ToLine())));
        visited.ShouldBeGreaterThanOrEqualTo(5);
    }
}
