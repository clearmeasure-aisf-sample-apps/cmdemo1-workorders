using Microsoft.Playwright;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Breadth-first crawler for dynamic exploration acceptance tests. Visits same-origin pages reachable
/// from "/" through <c>&lt;a href&gt;</c> links and records runtime problems no scripted test looks for:
/// 5xx HTTP responses, console errors, unhandled page errors, and a visible <c>#blazor-error-ui</c>.
/// Limits: at most <see cref="MaxPages"/> pages, max depth <see cref="MaxDepth"/>; no form submission.
/// </summary>
internal sealed class ExplorationCrawler
{
    private const int MaxPages = 40;
    private const int MaxDepth = 3;

    private static readonly string[] SkippedPathPrefixes = ["/logout", "/_framework"];

    // Benign console errors emitted by the platform, not app bugs. Narrowly scoped: each entry must
    // be an exact message observed on the unmodified app. Never ignore 5xx or blazor-error-ui here.
    private static readonly string[] IgnoredConsoleMessages = [];

    private readonly IPage _page;
    private readonly Uri _baseUri;
    private readonly List<ExplorationIssue> _issues = [];
    private readonly Queue<(string Path, int Depth)> _pending = new();
    private readonly HashSet<string> _visited = new(StringComparer.Ordinal);

    /// <summary>Creates a crawler for <paramref name="page"/> rooted at <paramref name="baseUrl"/>.</summary>
    public ExplorationCrawler(IPage page, string baseUrl)
    {
        _page = page;
        _baseUri = new Uri(baseUrl);
    }

    /// <summary>Issues observed during the crawl.</summary>
    public IReadOnlyList<ExplorationIssue> FoundIssues => _issues;

    /// <summary>Runs the breadth-first crawl from "/". Returns the number of pages visited.</summary>
    public async Task<int> CrawlAsync()
    {
        _page.Response += OnResponse;
        _page.Console += OnConsole;
        _page.PageError += OnPageError;
        try
        {
            var visited = 0;
            _pending.Enqueue(("/", 0));
            while (_pending.Count > 0 && visited < MaxPages)
            {
                var (path, depth) = _pending.Dequeue();
                if (!_visited.Add(path))
                {
                    continue;
                }

                visited++;
                await VisitAsync(path, depth);
            }

            return visited;
        }
        finally
        {
            _page.Response -= OnResponse;
            _page.Console -= OnConsole;
            _page.PageError -= OnPageError;
        }
    }

    private async Task VisitAsync(string path, int depth)
    {
        try
        {
            await _page.GotoAsync(BuildUrl(path), new PageGotoOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 60_000
            });
        }
        catch (Exception ex)
        {
            _issues.Add(new ExplorationIssue(path, "Navigation", ex.Message));
            return;
        }

        await WaitForRenderAsync();
        if (await _page.Locator("#blazor-error-ui").IsVisibleAsync())
        {
            _issues.Add(new ExplorationIssue(path, "BlazorErrorUi", "blazor-error-ui is visible"));
        }

        await EnqueueLinksAsync(depth);
    }

    private string BuildUrl(string path) =>
        _baseUri.GetLeftPart(UriPartial.Authority) + path;

    // The document 'load' event fires before Blazor WebAssembly renders; wait until the loading spinner
    // is gone (rendered) or the error UI is shown (failed render — recorded separately as an issue).
    private async Task WaitForRenderAsync()
    {
        const string predicate = """
            () => {
                const ui = document.querySelector('#blazor-error-ui');
                const errorVisible = !!ui && getComputedStyle(ui).display !== 'none';
                return errorVisible || !document.querySelector('#app .loading-progress');
            }
            """;
        try
        {
            await _page.WaitForFunctionAsync(predicate, null, new PageWaitForFunctionOptions { Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            // Stuck on the loading spinner; crawl the page as-is.
        }
    }

    private async Task EnqueueLinksAsync(int depth)
    {
        if (depth >= MaxDepth)
        {
            return;
        }

        var hrefs = await _page.EvaluateAsync<string[]>("() => Array.from(document.querySelectorAll('#app a[href]')).map(a => a.getAttribute('href'))");
        foreach (var href in hrefs)
        {
            var candidate = Normalize(href);
            if (candidate is not null)
            {
                _pending.Enqueue((candidate, depth + 1));
            }
        }
    }

    /// <summary>Resolves <paramref name="href"/> to a same-origin path without query/fragment, or null to skip.</summary>
    private string? Normalize(string? href)
    {
        if (string.IsNullOrWhiteSpace(href))
        {
            return null;
        }

        var uri = new Uri(new Uri(_page.Url), href);
        if (!IsSameOrigin(uri))
        {
            return null;
        }

        var path = uri.AbsolutePath;
        var skipped = SkippedPathPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));
        return skipped ? null : path;
    }

    private bool IsSameOrigin(Uri uri) =>
        uri.Scheme == _baseUri.Scheme && string.Equals(uri.Host, _baseUri.Host, StringComparison.OrdinalIgnoreCase)
        && uri.Port == _baseUri.Port;

    private void OnResponse(object? sender, IResponse e)
    {
        if (e.Status >= 500)
        {
            _issues.Add(new ExplorationIssue(CurrentPath(), "Server5xx", $"{e.Status} {e.Request.Method} {e.Url}"));
        }
    }

    private void OnConsole(object? sender, IConsoleMessage e)
    {
        if (e.Type != "error" || IgnoredConsoleMessages.Contains(e.Text))
        {
            return;
        }

        _issues.Add(new ExplorationIssue(CurrentPath(), "ConsoleError", e.Text));
    }

    private void OnPageError(object? sender, string error)
    {
        _issues.Add(new ExplorationIssue(CurrentPath(), "PageError", error));
    }

    private string CurrentPath()
    {
        var absolute = _page.Url;
        var cut = absolute.IndexOf(_baseUri.Authority, StringComparison.Ordinal);
        return cut >= 0 ? absolute[(cut + _baseUri.Authority.Length)..] : absolute;
    }
}
