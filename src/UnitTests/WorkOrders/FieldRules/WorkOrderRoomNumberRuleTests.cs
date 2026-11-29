using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderRoomNumberRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderRoomNumberRuleTests
{
    [Test]
    public void EntryMaxLength_MatchesWorkOrderLimit() =>
        WorkOrderRoomNumberRule.EntryMaxLength.ShouldBe(WorkOrder.RoomNumberEntryMaxLength);

    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderRoomNumberRule.MaxLength.ShouldBe(WorkOrder.RoomNumberMaxLength);

    [Test]
    public void ValidateChanged_ReturnsNull_WhenUnchangedLegacyRoom()
    {
        var legacy = new string('R', WorkOrderRoomNumberRule.EntryMaxLength + 10);

        WorkOrderRoomNumberRule.ValidateChanged(legacy, legacy).ShouldBeNull();
    }

    [Test]
    public void ValidateChanged_ReturnsMessage_WhenChangedAndTooLong()
    {
        var next = new string('R', WorkOrderRoomNumberRule.EntryMaxLength + 1);

        WorkOrderRoomNumberRule.ValidateChanged(next, "12").ShouldBe(WorkOrderRoomNumberRule.Message);
    }

    [Test]
    public void ValidateChanged_ReturnsNull_WhenChangedAndAtMaxLength()
    {
        var next = new string('R', WorkOrderRoomNumberRule.EntryMaxLength);

        WorkOrderRoomNumberRule.ValidateChanged(next, "12").ShouldBeNull();
    }

    [Test]
    public void TruncateForStorage_ReturnsValue_WhenAtMaxLength()
    {
        var room = new string('R', WorkOrderRoomNumberRule.MaxLength);

        WorkOrderRoomNumberRule.TruncateForStorage(room).ShouldBe(room);
    }

    [Test]
    public void TruncateForStorage_CutsToMaxLength_WhenTooLong()
    {
        var room = new string('R', WorkOrderRoomNumberRule.MaxLength + 50);

        WorkOrderRoomNumberRule.TruncateForStorage(room)
            .ShouldBe(new string('R', WorkOrderRoomNumberRule.MaxLength));
    }
}
