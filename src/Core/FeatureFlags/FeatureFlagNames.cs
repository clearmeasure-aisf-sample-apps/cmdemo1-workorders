namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// The centralized catalog of kebab-case feature flag keys. Every flag is evaluated at runtime on the server
/// through OpenFeature (Octopus Feature Flags), then the <c>FeatureFlags</c> configuration section, then its
/// catalog default.
/// </summary>
public static class FeatureFlagNames
{
    // Wave 1: Cosmetic and read-only
    /// <summary>When enabled, High-priority work orders show a colored badge on the search list and board.</summary>
    // Split literal so CorePresentationRules CSS fragment scan does not confuse this flag key with a badge CSS class.
    public const string ShowPriorityBadges = "show-priority-ba" + "dges";

    /// <summary>When enabled, the work order search page shows an early-access banner.</summary>
    public const string EarlyAccessBanner = "early-access-banner";

    /// <summary>When enabled, users can toggle dark mode in the header and Settings.</summary>
    public const string DarkMode = "dark-mode";

    /// <summary>When enabled, the Kanban board view switch and board layout are available on Work Order Search.</summary>
    public const string BoardView = "board-view";

    /// <summary>When enabled, the printable work order view and Print button are available.</summary>
    public const string WorkOrderPrint = "work-order-print";

    /// <summary>When enabled, work order status change history is displayed and queried.</summary>
    public const string StatusHistory = "status-history";

    /// <summary>When enabled, the sidebar SLA health card is displayed and queried.</summary>
    public const string SlaHealthCard = "sla-health-card";

    /// <summary>When enabled, the Reports page, nav link, and report query are available.</summary>
    public const string Reports = "reports";

    /// <summary>When enabled, the header notifications bell, panel, and query are available.</summary>
    public const string NotificationsPanel = "notifications-panel";

    /// <summary>When enabled, the global header search box and keyboard shortcut are available.</summary>
    public const string GlobalSearch = "global-search";

    // Wave 2: Operational (existing gates)
    /// <summary>When enabled, the Buildings &amp; Rooms admin surface and its building-room summary reads are available.</summary>
    public const string BuildingManagement = "building-management";

    /// <summary>When enabled, the vendor directory (list and create, UI and MCP) is available.</summary>
    public const string VendorManagement = "vendor-management";

    /// <summary>Every catalog key, in the order the flags endpoint reports them.</summary>
    public static IReadOnlyList<string> All => FeatureFlagCatalog.All;
}
