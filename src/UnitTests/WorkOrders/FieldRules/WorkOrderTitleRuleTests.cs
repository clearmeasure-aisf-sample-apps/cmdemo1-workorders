using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderTitleRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderTitleRuleTests
{
    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderTitleRule.MaxLength.ShouldBe(WorkOrder.TitleMaxLength);

    [Test]
    public void Validate_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderTitleRule.Validate(new string('T', WorkOrder.TitleMaxLength)).ShouldBeNull();

    [Test]
    public void Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderTitleRule.Validate(new string('T', WorkOrder.TitleMaxLength + 1))
            .ShouldBe(WorkOrderTitleRule.Message);

    [Test]
    public void Validate_ReturnsNull_WhenNull() =>
        WorkOrderTitleRule.Validate(null).ShouldBeNull();
}
