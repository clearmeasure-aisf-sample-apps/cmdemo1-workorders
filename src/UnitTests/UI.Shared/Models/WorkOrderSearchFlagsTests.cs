using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class WorkOrderSearchFlagsTests
{
    [Test]
    public async Task LoadAsync_Should_PopulateAllSearchFlagsFromEvaluator()
    {
        var stub = new StubFeatureFlags(
            showPriorityBadges: true,
            buildingManagement: false,
            earlyAccessBanner: true)
            .With(FeatureFlagNames.BoardView, false)
            .With(FeatureFlagNames.WaitingOnVendor, false)
            .With(FeatureFlagNames.SavedSearchViews, false)
            .With(FeatureFlagNames.BulkActions, false)
            .With(FeatureFlagNames.CsvExport, false);

        var loaded = await WorkOrderSearchFlags.LoadAsync(stub);

        loaded.ShowPriorityBadges.ShouldBeTrue();
        loaded.BuildingManagement.ShouldBeFalse();
        loaded.EarlyAccessBanner.ShouldBeTrue();
        loaded.BoardView.ShouldBeFalse();
        loaded.WaitingOnVendor.ShouldBeFalse();
        loaded.SavedSearchViews.ShouldBeFalse();
        loaded.BulkActions.ShouldBeFalse();
        loaded.CsvExport.ShouldBeFalse();
    }

    [Test]
    public async Task NormalizeState_Should_ClearWaitingOnVendorOnly_When_FlagIsOff()
    {
        var state = new WorkOrderSearchUrlState { WaitingOnVendorOnly = true, OpenOnly = true };
        var enabled = await WorkOrderSearchFlags.LoadAsync(new StubFeatureFlags().With(FeatureFlagNames.WaitingOnVendor, true));

        WorkOrderSearchFlags.Default.NormalizeState(state).WaitingOnVendorOnly.ShouldBeFalse();
        enabled.NormalizeState(state).WaitingOnVendorOnly.ShouldBeTrue();
    }

    [Test]
    public async Task IsBoardView_Should_RequireBoardViewFlagAndBoardSelection()
    {
        var boardState = new WorkOrderSearchUrlState { View = SearchView.Board };
        var disabled = await WorkOrderSearchFlags.LoadAsync(new StubFeatureFlags().With(FeatureFlagNames.BoardView, false));
        var enabled = await WorkOrderSearchFlags.LoadAsync(new StubFeatureFlags().With(FeatureFlagNames.BoardView, true));

        disabled.IsBoardView(boardState).ShouldBeFalse();
        enabled.IsBoardView(boardState).ShouldBeTrue();
        enabled.IsBoardView(WorkOrderSearchUrlState.Default).ShouldBeFalse();
    }
}
