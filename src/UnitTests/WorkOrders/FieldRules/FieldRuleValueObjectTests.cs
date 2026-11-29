using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the per-field <see cref="WorkOrderTitleRule"/> and sibling rule value objects.
/// </summary>
[TestFixture]
public class FieldRuleValueObjectTests
{
    [Test]
    public void TitleRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderTitleRule.MaxLength.ShouldBe(WorkOrder.TitleMaxLength);

    [Test]
    public void TitleRule_Validate_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderTitleRule.Validate(new string('T', WorkOrder.TitleMaxLength)).ShouldBeNull();

    [Test]
    public void TitleRule_Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderTitleRule.Validate(new string('T', WorkOrder.TitleMaxLength + 1))
            .ShouldBe(WorkOrderTitleRule.Message);

    [Test]
    public void TitleRule_Validate_ReturnsNull_WhenNull() =>
        WorkOrderTitleRule.Validate(null).ShouldBeNull();

    [Test]
    public void DescriptionRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderDescriptionRule.MaxLength.ShouldBe(WorkOrder.DescriptionMaxLength);

    [Test]
    public void DescriptionRule_Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderDescriptionRule.Validate(new string('D', WorkOrder.DescriptionMaxLength + 1))
            .ShouldBe(WorkOrderDescriptionRule.Message);

    [Test]
    public void BuildingRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderBuildingRule.MaxLength.ShouldBe(WorkOrder.BuildingMaxLength);

    [Test]
    public void BuildingRule_Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderBuildingRule.Validate(new string('B', WorkOrder.BuildingMaxLength + 1))
            .ShouldBe(WorkOrderBuildingRule.Message);

    [Test]
    public void BuildingRule_ValidateCsv_UsesCsvWording_WhenOverMaxLength() =>
        WorkOrderBuildingRule.ValidateCsv(new string('B', WorkOrder.BuildingMaxLength + 1))
            .ShouldBe(WorkOrderFieldRules.BuildingMustBeAtMost);

    [Test]
    public void BuildingRule_ValidateCsv_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderBuildingRule.ValidateCsv(new string('B', WorkOrder.BuildingMaxLength)).ShouldBeNull();

    [Test]
    public void FloorRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderFloorRule.MaxLength.ShouldBe(WorkOrder.FloorMaxLength);

    [Test]
    public void FloorRule_CannotExceed_MatchesPreRefactorWording() =>
        WorkOrderFloorRule.CannotExceed.ShouldBe("Floor cannot exceed 20 characters.");

    [Test]
    public void FloorRule_Error_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderFloorRule.Error(new string('F', WorkOrder.FloorMaxLength)).ShouldBeNull();

    [Test]
    public void FloorRule_Error_ReturnsCannotExceed_WhenOverMaxLength() =>
        WorkOrderFloorRule.Error(new string('F', WorkOrder.FloorMaxLength + 1))
            .ShouldBe(WorkOrderFloorRule.CannotExceed);

    [Test]
    public void InstructionsRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderInstructionsRule.MaxLength.ShouldBe(WorkOrder.InstructionsMaxLength);

    [Test]
    public void InstructionsRule_CannotExceed_MatchesPreRefactorWording() =>
        WorkOrderInstructionsRule.CannotExceed.ShouldBe("Instructions cannot exceed 4000 characters.");

    [Test]
    public void InstructionsRule_Error_ReturnsCannotExceed_WhenOverMaxLength() =>
        WorkOrderInstructionsRule.Error(new string('I', WorkOrder.InstructionsMaxLength + 1))
            .ShouldBe(WorkOrderInstructionsRule.CannotExceed);

    [Test]
    public void InstructionsRule_Error_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderInstructionsRule.Error(new string('I', WorkOrder.InstructionsMaxLength)).ShouldBeNull();

    [Test]
    public void ReasonRule_MaxLength_MatchesCommandLimit() =>
        WorkOrderReasonRule.MaxLength.ShouldBe(InProgressToAssignedCommand.ReasonMaxLength);

    [Test]
    public void ReasonRule_Validate_ReturnsRequired_WhenNull() =>
        WorkOrderReasonRule.Validate(null).ShouldBe(WorkOrderReasonRule.RequiredMessage);

    [Test]
    public void ReasonRule_Validate_ReturnsRequired_WhenWhitespaceOnly() =>
        WorkOrderReasonRule.Validate("   ").ShouldBe(WorkOrderReasonRule.RequiredMessage);

    [Test]
    public void ReasonRule_Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderReasonRule.Validate(new string('r', WorkOrderReasonRule.MaxLength + 1))
            .ShouldBe(WorkOrderReasonRule.Message);

    [Test]
    public void ReasonRule_Validate_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderReasonRule.Validate(new string('r', WorkOrderReasonRule.MaxLength)).ShouldBeNull();

    [Test]
    public void RoomNumberRule_EntryMaxLength_MatchesWorkOrderLimit() =>
        WorkOrderRoomNumberRule.EntryMaxLength.ShouldBe(WorkOrder.RoomNumberEntryMaxLength);

    [Test]
    public void RoomNumberRule_MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderRoomNumberRule.MaxLength.ShouldBe(WorkOrder.RoomNumberMaxLength);

    [Test]
    public void RoomNumberRule_ValidateChanged_ReturnsNull_WhenUnchangedLegacyRoom()
    {
        var legacy = new string('R', WorkOrderRoomNumberRule.EntryMaxLength + 10);

        WorkOrderRoomNumberRule.ValidateChanged(legacy, legacy).ShouldBeNull();
    }

    [Test]
    public void RoomNumberRule_ValidateChanged_ReturnsMessage_WhenChangedAndTooLong()
    {
        var next = new string('R', WorkOrderRoomNumberRule.EntryMaxLength + 1);

        WorkOrderRoomNumberRule.ValidateChanged(next, "12").ShouldBe(WorkOrderRoomNumberRule.Message);
    }

    [Test]
    public void RoomNumberRule_ValidateChanged_ReturnsNull_WhenChangedAndAtMaxLength()
    {
        var next = new string('R', WorkOrderRoomNumberRule.EntryMaxLength);

        WorkOrderRoomNumberRule.ValidateChanged(next, "12").ShouldBeNull();
    }

    [Test]
    public void RoomNumberRule_TruncateForStorage_ReturnsValue_WhenAtMaxLength()
    {
        var room = new string('R', WorkOrderRoomNumberRule.MaxLength);

        WorkOrderRoomNumberRule.TruncateForStorage(room).ShouldBe(room);
    }

    [Test]
    public void RoomNumberRule_TruncateForStorage_CutsToMaxLength_WhenTooLong()
    {
        var room = new string('R', WorkOrderRoomNumberRule.MaxLength + 50);

        WorkOrderRoomNumberRule.TruncateForStorage(room)
            .ShouldBe(new string('R', WorkOrderRoomNumberRule.MaxLength));
    }
}
