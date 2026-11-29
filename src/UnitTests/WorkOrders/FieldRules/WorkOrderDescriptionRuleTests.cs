using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderDescriptionRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderDescriptionRuleTests
{
    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderDescriptionRule.MaxLength.ShouldBe(WorkOrder.DescriptionMaxLength);

    [Test]
    public void Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderDescriptionRule.Validate(new string('D', WorkOrder.DescriptionMaxLength + 1))
            .ShouldBe(WorkOrderDescriptionRule.Message);
}
