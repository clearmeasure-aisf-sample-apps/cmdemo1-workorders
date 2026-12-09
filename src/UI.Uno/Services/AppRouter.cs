namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>
/// URL-aware router syncing browser location (<c>window.history</c>) with the Uno Shell content frame
/// so direct links and Playwright <c>WaitForURLAsync</c> match every route.
/// </summary>
public sealed class AppRouter
{
    /// <summary>Current relative URL (path + query string, leading slash).</summary>
    public string CurrentUrl { get; private set; } = "/";

    /// <summary>Raised whenever navigation changes the active route.</summary>
    public event Action<string>? Navigated;

    /// <summary>Initializes the router from the browser's current URL.</summary>
    public string ReadInitialUrl()
    {
        var url = BrowserInterop.GetRelativeUrl();
        CurrentUrl = string.IsNullOrWhiteSpace(url) ? "/" : url;
        return CurrentUrl;
    }

    /// <summary>Navigates to <paramref name="relativeUrl"/> and updates browser history.</summary>
    public void NavigateTo(string relativeUrl, bool replace = false)
    {
        var normalized = Normalize(relativeUrl);
        CurrentUrl = normalized;
        BrowserInterop.SetUrl(normalized, replace);
        Navigated?.Invoke(normalized);
    }

    /// <summary>Updates browser history URL without triggering a full page reload.</summary>
    public void UpdateUrlOnly(string relativeUrl)
    {
        var normalized = Normalize(relativeUrl);
        CurrentUrl = normalized;
        BrowserInterop.SetUrl(normalized, replace: true);
    }

    /// <summary>Parses the query string of <paramref name="relativeUrl"/> into a case-insensitive dictionary.</summary>
    public static Dictionary<string, string?> ParseQuery(string relativeUrl)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var qIndex = relativeUrl.IndexOf('?');
        if (qIndex < 0 || qIndex + 1 >= relativeUrl.Length)
        {
            return result;
        }

        foreach (var pair in relativeUrl[(qIndex + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            var key = eq < 0 ? pair : pair[..eq];
            var val = eq < 0 ? "" : Uri.UnescapeDataString(pair[(eq + 1)..].Replace('+', ' '));
            result[Uri.UnescapeDataString(key)] = val;
        }

        return result;
    }

    /// <summary>Extracts the lowercase path without query string or trailing slash.</summary>
    public static string ExtractPath(string relativeUrl)
    {
        var qIndex = relativeUrl.IndexOf('?');
        var path = qIndex < 0 ? relativeUrl : relativeUrl[..qIndex];
        var trimmed = path.Trim('/');
        return "/" + trimmed.ToLowerInvariant();
    }

    private static string Normalize(string relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl))
        {
            return "/";
        }

        return relativeUrl.StartsWith('/') ? relativeUrl : "/" + relativeUrl;
    }
}
