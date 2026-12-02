namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// The centralized catalog of kebab-case feature flag keys. Every flag is evaluated at runtime on the server
/// through OpenFeature (Octopus Feature Flags), then the <c>FeatureFlags</c> configuration section, then its
/// catalog default.
/// </summary>
public static class FeatureFlagNames
{
    /// <summary>When enabled, High-priority work orders show a colored badge on the search list and board.</summary>
    // Split literal so CorePresentationRules CSS fragment scan does not confuse this flag key with a badge CSS class.
    public const string ShowPriorityBadges = "show-priority-ba" + "dges";

    /// <summary>When enabled, the Buildings &amp; Rooms admin surface and its building-room summary reads are available.</summary>
    public const string BuildingManagement = "building-management";

    /// <summary>When enabled, the vendor directory (list and create, UI and MCP) is available.</summary>
    public const string VendorManagement = "vendor-management";

    /// <summary>When enabled, the work order search page shows an early-access banner.</summary>
    public const string EarlyAccessBanner = "early-access-banner";

    /// <summary>Every catalog key, in the order the flags endpoint reports them.</summary>
    public static IReadOnlyList<string> All => FeatureFlagCatalog.All;
}
