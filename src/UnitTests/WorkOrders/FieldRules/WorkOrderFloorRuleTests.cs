using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderFloorRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderFloorRuleTests
{
    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderFloorRule.MaxLength.ShouldBe(WorkOrder.FloorMaxLength);

    [Test]
    public void CannotExceed_MatchesPreRefactorWording() =>
        WorkOrderFloorRule.CannotExceed.ShouldBe("Floor cannot exceed 20 characters.");

    [Test]
    public void Error_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderFloorRule.Error(new string('F', WorkOrder.FloorMaxLength)).ShouldBeNull();

    [Test]
    public void Error_ReturnsCannotExceed_WhenOverMaxLength() =>
        WorkOrderFloorRule.Error(new string('F', WorkOrder.FloorMaxLength + 1))
            .ShouldBe(WorkOrderFloorRule.CannotExceed);
}
