using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Unit tests for the <see cref="WorkOrderReasonRule"/> value object.
/// </summary>
[TestFixture]
public class WorkOrderReasonRuleTests
{
    [Test]
    public void MaxLength_MatchesCommandLimit() =>
        WorkOrderReasonRule.MaxLength.ShouldBe(InProgressToAssignedCommand.ReasonMaxLength);

    [Test]
    public void Validate_ReturnsRequired_WhenNull() =>
        WorkOrderReasonRule.Validate(null).ShouldBe(WorkOrderReasonRule.RequiredMessage);

    [Test]
    public void Validate_ReturnsRequired_WhenWhitespaceOnly() =>
        WorkOrderReasonRule.Validate("   ").ShouldBe(WorkOrderReasonRule.RequiredMessage);

    [Test]
    public void Validate_ReturnsMessage_WhenOverMaxLength() =>
        WorkOrderReasonRule.Validate(new string('r', WorkOrderReasonRule.MaxLength + 1))
            .ShouldBe(WorkOrderReasonRule.Message);

    [Test]
    public void Validate_ReturnsNull_WhenAtMaxLength() =>
        WorkOrderReasonRule.Validate(new string('r', WorkOrderReasonRule.MaxLength)).ShouldBeNull();
}
