using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class WorkOrderManageFlagsTests
{
    [Test]
    public async Task LoadAsync_Should_PopulateAllManageFlagsFromEvaluator()
    {
        var stub = new StubFeatureFlags()
            .With(FeatureFlagNames.WorkOrderPrint, false)
            .With(FeatureFlagNames.StatusHistory, false)
            .With(FeatureFlagNames.WorkOrderAttachments, false)
            .With(FeatureFlagNames.VoiceDictation, false)
            .With(FeatureFlagNames.SpeechReadAloud, false)
            .With(FeatureFlagNames.WaitingOnVendor, false)
            .With(FeatureFlagNames.WorkOrderChat, false)
            .With(FeatureFlagNames.AbAssignPicker, true);

        var loaded = await WorkOrderManageFlags.LoadAsync(stub);

        loaded.WorkOrderPrint.ShouldBeFalse();
        loaded.StatusHistory.ShouldBeFalse();
        loaded.WorkOrderAttachments.ShouldBeFalse();
        loaded.VoiceDictation.ShouldBeFalse();
        loaded.SpeechReadAloud.ShouldBeFalse();
        loaded.WaitingOnVendor.ShouldBeFalse();
        loaded.WorkOrderChat.ShouldBeFalse();
        loaded.AbAssignPicker.ShouldBeTrue();
    }

    [Test]
    public async Task LoadAsync_Should_DefaultAbAssignPickerToFalse()
    {
        var loaded = await WorkOrderManageFlags.LoadAsync(new StubFeatureFlags());

        loaded.AbAssignPicker.ShouldBeFalse();
    }

    [Test]
    public async Task FilterCommands_Should_ExcludeWaitingOnVendorTransitions_When_FlagIsOff()
    {
        var user = EmployeeBuilder.Create("worker").WithRole("Tech", false, true).Build();
        var order = WorkOrderBuilder.Create().WithStatus(WorkOrderStatus.InProgress).AssignedTo(user).Build();
        IStateCommand[] commands =
        [
            new InProgressToWaitingOnVendorCommand(order, user),
            new WaitingOnVendorToInProgressCommand(order, user),
            new WaitingOnVendorToCancelledCommand(order, user),
            new InProgressToCompleteCommand(order, user)
        ];
        var flagsOff = await WorkOrderManageFlags.LoadAsync(new StubFeatureFlags().With(FeatureFlagNames.WaitingOnVendor, false));
        var flagsOn = await WorkOrderManageFlags.LoadAsync(new StubFeatureFlags().With(FeatureFlagNames.WaitingOnVendor, true));

        var filteredOff = flagsOff.FilterCommands(commands).ToArray();
        var filteredOn = flagsOn.FilterCommands(commands).ToArray();

        filteredOff.ShouldHaveSingleItem().ShouldBeOfType<InProgressToCompleteCommand>();
        filteredOn.Length.ShouldBe(4);
    }
}
