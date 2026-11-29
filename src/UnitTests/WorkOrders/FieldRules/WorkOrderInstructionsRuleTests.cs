using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderInstructionsRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderInstructionsRuleTests
{
    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderInstructionsRule.MaxLength.ShouldBe(WorkOrder.InstructionsMaxLength);

    [Test]
    public void CannotExceed_MatchesPreRefactorWording() =>
        WorkOrderInstructionsRule.CannotExceed.ShouldBe("Instructions cannot exceed 4000 characters.");

    [Test]
    public void Error_ReturnsCannotExceed_WhenOverMaxLength() =>
        WorkOrderInstructionsRule.Error(new string('I', WorkOrder.InstructionsMaxLength + 1))
            .ShouldBe(WorkOrderInstructionsRule.CannotExceed);

    [Test]
    public void Error_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderInstructionsRule.Error(new string('I', WorkOrder.InstructionsMaxLength)).ShouldBeNull();
}
