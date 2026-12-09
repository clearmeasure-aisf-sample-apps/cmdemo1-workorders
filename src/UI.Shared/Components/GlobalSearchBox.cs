namespace ClearMeasure.Bootcamp.UI.Shared.Components;

/// <summary>Automation identifiers and URL builder for the global search box.</summary>
public static class GlobalSearchBox
{
    /// <summary>Element automation IDs rendered by the global search box.</summary>
    public enum Elements
    {
        GlobalSearchInput,
        GlobalSearchSlashHint,
        GlobalSearchToggle
    }

    /// <summary>Search page URL for free text; the bare search page when the text is blank.</summary>
    public static string WorkOrderSearchUrl(string? text) =>
        string.IsNullOrWhiteSpace(text) ? "workorder/search" : $"workorder/search?Q={Uri.EscapeDataString(text.Trim())}";
}
