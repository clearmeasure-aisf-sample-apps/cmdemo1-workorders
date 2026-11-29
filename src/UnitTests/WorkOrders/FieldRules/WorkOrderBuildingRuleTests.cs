using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderBuildingRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderBuildingRuleTests
{
    [Test]
    public void MaxLength_MatchesWorkOrderLimit() =>
        WorkOrderBuildingRule.MaxLength.ShouldBe(WorkOrder.BuildingMaxLength);

    [Test]
    public void Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderBuildingRule.Validate(new string('B', WorkOrder.BuildingMaxLength + 1))
            .ShouldBe(WorkOrderBuildingRule.Message);

    [Test]
    public void ValidateCsv_UsesCsvWording_WhenOverMaxLength() =>
        WorkOrderBuildingRule.ValidateCsv(new string('B', WorkOrder.BuildingMaxLength + 1))
            .ShouldBe(WorkOrderFieldRules.BuildingMustBeAtMost);

    [Test]
    public void ValidateCsv_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderBuildingRule.ValidateCsv(new string('B', WorkOrder.BuildingMaxLength)).ShouldBeNull();
}
