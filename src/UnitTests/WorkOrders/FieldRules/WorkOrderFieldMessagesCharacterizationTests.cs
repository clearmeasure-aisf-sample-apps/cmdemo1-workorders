using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.WorkOrders.FieldRules;

/// <summary>
/// Pins the MCP work-order required-field messages to the wording that shipped before #1805.
/// </summary>
[TestFixture]
public class WorkOrderFieldMessagesCharacterizationTests
{
    [Test]
    public void DescriptionRequired_MatchesMcpCreateWording()
    {
        WorkOrderFieldMessages.DescriptionRequired.ShouldBe("Description is required.");
    }

    [Test]
    public void TitleFieldRequired_MatchesMcpSaveWording()
    {
        WorkOrderFieldMessages.TitleFieldRequired.ShouldBe("The Title field is required.");
    }

    [Test]
    public void WorkOrderNumberRequired_MatchesMcpEditWording()
    {
        WorkOrderFieldMessages.WorkOrderNumberRequired.ShouldBe("Work order number is required.");
    }
}
