using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

[TestFixture]
public class AddWorkOrderCommentCommandTests
{
    private static readonly DateTime Created = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Test]
    public void CreateComment_ShouldDefaultToGeneratedIdAndGivenFields()
    {
        var workOrderId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var comment = new AddWorkOrderCommentCommand(workOrderId, authorId, "Hello").CreateComment(Created);

        comment.Id.ShouldNotBe(Guid.Empty);
        comment.WorkOrderId.ShouldBe(workOrderId);
        comment.AuthorEmployeeId.ShouldBe(authorId);
        comment.Text.ShouldBe("Hello");
        comment.CreatedDate.ShouldBe(Created);
    }

    [Test]
    public void CreateComment_ShouldTrimSurroundingWhitespace()
    {
        var comment = new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), "  padded  ")
            .CreateComment(Created);

        comment.Text.ShouldBe("padded");
    }

    [Test]
    public void CreateComment_ShouldThrow_WhenTextIsEmpty()
    {
        var action = () => new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), " \t ")
            .CreateComment(Created);

        action.ShouldThrow<ArgumentException>()
            .Message.ShouldStartWith(WorkOrderCommentRule.RequiredMessage);
    }

    [Test]
    public void CreateComment_ShouldThrow_WhenTextIsTooLong()
    {
        var action = () => new AddWorkOrderCommentCommand(Guid.NewGuid(), Guid.NewGuid(), new string('x', WorkOrderCommentRule.MaxLength + 1))
            .CreateComment(Created);

        action.ShouldThrow<ArgumentException>()
            .Message.ShouldStartWith(WorkOrderCommentRule.Message);
    }

    [Test]
    public void Rule_Validate_ShouldMatchCommandMessages()
    {
        WorkOrderCommentRule.Validate(null).ShouldBe(WorkOrderCommentRule.RequiredMessage);
        WorkOrderCommentRule.Validate(" ").ShouldBe(WorkOrderCommentRule.RequiredMessage);
        WorkOrderCommentRule.Validate(new string('x', WorkOrderCommentRule.MaxLength + 1)).ShouldBe(WorkOrderCommentRule.Message);
        WorkOrderCommentRule.Validate("ok").ShouldBeNull();
    }

    [Test]
    public void Rule_Normalize_ShouldTrimAndNeverReturnNull()
    {
        WorkOrderCommentRule.Normalize(null).ShouldBe(string.Empty);
        WorkOrderCommentRule.Normalize("  a  ").ShouldBe("a");
    }
}
