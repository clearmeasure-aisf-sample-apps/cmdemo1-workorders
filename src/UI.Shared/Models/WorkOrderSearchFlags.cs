using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Services;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// Resolved feature flags governing <see cref="Pages.WorkOrderSearch"/> UI surfaces.
/// </summary>
public sealed record WorkOrderSearchFlags
{
    /// <summary>All-disabled baseline before initialization completes.</summary>
    public static WorkOrderSearchFlags Default { get; } = new();

    /// <summary>Gets whether High-priority badges are displayed.</summary>
    public bool ShowPriorityBadges { get; private init; }

    /// <summary>Gets whether the early-access banner is displayed.</summary>
    public bool EarlyAccessBanner { get; private init; }

    /// <summary>Gets whether Building filter options are loaded.</summary>
    public bool BuildingManagement { get; private init; }

    /// <summary>Gets whether the Kanban board view switch and board layout are enabled.</summary>
    public bool BoardView { get; private init; }

    /// <summary>Gets whether the Waiting on Vendor filter switch is enabled.</summary>
    public bool WaitingOnVendor { get; private init; }

    /// <summary>Gets whether the Saved views menu is enabled.</summary>
    public bool SavedSearchViews { get; private init; }

    /// <summary>Gets whether row selection checkboxes and the bulk action bar are enabled.</summary>
    public bool BulkActions { get; private init; }

    /// <summary>Gets whether CSV export buttons are enabled.</summary>
    public bool CsvExport { get; private init; }

    /// <summary>Evaluates all search page flags using <paramref name="featureFlags"/>.</summary>
    public static async Task<WorkOrderSearchFlags> LoadAsync(IFeatureFlags featureFlags) => new()
    {
        ShowPriorityBadges = await featureFlags.IsEnabledAsync(FeatureFlagNames.ShowPriorityBadges),
        EarlyAccessBanner = await featureFlags.IsEnabledAsync(FeatureFlagNames.EarlyAccessBanner),
        BuildingManagement = await featureFlags.IsEnabledAsync(FeatureFlagNames.BuildingManagement),
        BoardView = await featureFlags.IsEnabledAsync(FeatureFlagNames.BoardView),
        WaitingOnVendor = await featureFlags.IsEnabledAsync(FeatureFlagNames.WaitingOnVendor),
        SavedSearchViews = await featureFlags.IsEnabledAsync(FeatureFlagNames.SavedSearchViews),
        BulkActions = await featureFlags.IsEnabledAsync(FeatureFlagNames.BulkActions),
        CsvExport = await featureFlags.IsEnabledAsync(FeatureFlagNames.CsvExport)
    };

    /// <summary>Clears flag-gated URL toggles when their flag is disabled.</summary>
    public WorkOrderSearchUrlState NormalizeState(WorkOrderSearchUrlState state) =>
        WaitingOnVendor ? state : state with { WaitingOnVendorOnly = false };

    /// <summary>True only when the board view flag is enabled and the URL selects board view.</summary>
    public bool IsBoardView(WorkOrderSearchUrlState state) =>
        BoardView && state.View == SearchView.Board;
}
