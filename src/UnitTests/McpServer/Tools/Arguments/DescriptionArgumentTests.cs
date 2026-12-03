using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.McpServer.Tools.Arguments;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer.Tools.Arguments;

[TestFixture]
public class DescriptionArgumentTests
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ShouldRequireTheDescription_WhenItIsBlank(string? text)
    {
        var description = DescriptionArgument.Parse(text);

        description.Value.ShouldBeNull();
        description.Error.ShouldBe(WorkOrderFieldMessages.DescriptionRequired);
    }

    [Test]
    public void ShouldReturnTheDescription_WhenItIsValid()
    {
        const string text = "Replace the fuse panel.";

        var description = DescriptionArgument.Parse(text);

        description.Value.ShouldBe(text);
        description.Error.ShouldBeNull();
    }

    [Test]
    public void ShouldAcceptTheDescription_WhenItHasTheMaximumLength()
    {
        var text = new string('x', WorkOrderDescriptionRule.MaxLength);

        var description = DescriptionArgument.Parse(text);

        description.Value.ShouldBe(text);
        description.Error.ShouldBeNull();
    }

    [Test]
    public void ShouldRejectTheDescription_WhenItIsLongerThanTheMaximum()
    {
        var text = new string('x', WorkOrderDescriptionRule.MaxLength + 1);

        var description = DescriptionArgument.Parse(text);

        description.Value.ShouldBeNull();
        description.Error.ShouldBe(WorkOrderDescriptionRule.Message);
    }
}
