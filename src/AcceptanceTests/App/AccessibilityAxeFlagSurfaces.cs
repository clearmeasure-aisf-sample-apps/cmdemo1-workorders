namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

/// <summary>
/// Catalog of feature-flag UI surfaces that page-load axe route scans never see.
/// Each surface appears only after an interaction (bell click, typed search, row selection,
/// status change through the UI) or a query-string view (board view via ?View=Board).
/// </summary>
public static class AccessibilityAxeFlagSurfaces
{
    /// <summary>Kanban board on Work Order Search, reached via <c>?View=Board</c> (flag <c>board-view</c>).</summary>
    public const string BoardView = "board-view";

    /// <summary>Header notifications panel, open after clicking the bell (flag <c>notifications-panel</c>).</summary>
    public const string NotificationsPanel = "notifications-panel";

    /// <summary>Header global search box with typed text (flag <c>global-search</c>).</summary>
    public const string GlobalSearch = "global-search";

    /// <summary>Saved views menu on Work Order Search, open after clicking the button (flag <c>saved-search-views</c>).</summary>
    public const string SavedSearchViews = "saved-search-views";

    /// <summary>Bulk action bar on Work Order Search, visible after selecting one row (flag <c>bulk-actions</c>).</summary>
    public const string BulkActions = "bulk-actions";

    /// <summary>Per-work-order AI chat panel on the manage page of an assigned work order (flag <c>work-order-chat</c>).</summary>
    public const string WorkOrderChat = "work-order-chat";

    /// <summary>Status change history on the manage page after at least one UI status change (flag <c>status-history</c>).</summary>
    public const string StatusHistory = "status-history";

    /// <summary>Every flag surface scanned, in stable order, with a human description for docs.</summary>
    public static IReadOnlyList<(string Key, string Description)> All { get; } =
    [
        (BoardView, "Kanban board on Work Order Search via ?View=Board"),
        (NotificationsPanel, "Header notifications panel, open after clicking the bell"),
        (GlobalSearch, "Header global search box focused with typed text"),
        (SavedSearchViews, "Saved views menu on Work Order Search, open after clicking the button"),
        (BulkActions, "Bulk action bar on Work Order Search, visible after selecting one row"),
        (WorkOrderChat, "Work order AI chat panel on the manage page of an assigned work order"),
        (StatusHistory, "Status change history on the manage page after a UI status change")
    ];
}
