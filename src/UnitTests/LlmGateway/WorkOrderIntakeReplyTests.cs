using ClearMeasure.Bootcamp.LlmGateway;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

[TestFixture]
public class WorkOrderIntakeReplyTests
{
    private static readonly DateOnly Today = new(2026, 4, 15);

    private const string ModelReply =
        """{"title": "Reset Tripped Breaker", "description": "The breaker keeps cutting out in the Youth Room.", "roomNumber": "Youth Room", "dueDate": "2026-04-16", "assigneeUserName": "nlarsen", "category": "Electrical"}""";

    [Test]
    public void Parse_WhenReplyIsTheModelsJson_ReturnsTheDraft()
    {
        var draft = WorkOrderIntakeReply.Parse(ModelReply, Today);

        draft.ShouldNotBeNull();
        draft.Title.ShouldBe("Reset Tripped Breaker");
        draft.Description.ShouldBe("The breaker keeps cutting out in the Youth Room.");
        draft.RoomNumber.ShouldBe("Youth Room");
        draft.DueDate.Value.ShouldBe(new DateOnly(2026, 4, 16));
        draft.DueDate.NeedsReview.ShouldBeFalse();
        draft.AssigneeUserName.ShouldBe("nlarsen");
        draft.Category.ShouldBe("Electrical");
    }

    [Test]
    public void Parse_WhenReplyIsInCodeFences_ReturnsTheDraft()
    {
        var draft = WorkOrderIntakeReply.Parse($"```json\n{ModelReply}\n```", Today);

        draft.ShouldNotBeNull();
        draft.Title.ShouldBe("Reset Tripped Breaker");
    }

    [Test]
    public void Parse_WhenDueDateIsInThePast_FlagsTheDueDateForReview()
    {
        var reply = ModelReply.Replace("2026-04-16", "2026-04-01", StringComparison.Ordinal);

        var draft = WorkOrderIntakeReply.Parse(reply, Today);

        draft.ShouldNotBeNull();
        draft.DueDate.Value.ShouldBeNull();
        draft.DueDate.NeedsReview.ShouldBeTrue();
    }

    [Test]
    public void Parse_WhenOptionalFieldsAreNull_ReturnsNullsAndTheDefaultCategory()
    {
        const string reply =
            """{"title": "Mow Lawn", "description": "The lawn needs mowing.", "roomNumber": null, "dueDate": null, "assigneeUserName": null, "category": ""}""";

        var draft = WorkOrderIntakeReply.Parse(reply, Today);

        draft.ShouldNotBeNull();
        draft.RoomNumber.ShouldBeNull();
        draft.DueDate.Value.ShouldBeNull();
        draft.DueDate.NeedsReview.ShouldBeFalse();
        draft.AssigneeUserName.ShouldBeNull();
        draft.Category.ShouldBe("General");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("I cannot help with that.")]
    [TestCase("{\"title\": \"Fix Sink\", \"description\": ")]
    [TestCase("{\"title\": \"\", \"description\": \"Something.\", \"category\": \"Plumbing\"}")]
    [TestCase("{\"title\": \"Fix Sink\", \"category\": \"Plumbing\"}")]
    public void Parse_WhenReplyIsNotADraft_ReturnsNull(string? reply)
    {
        var draft = WorkOrderIntakeReply.Parse(reply, Today);

        draft.ShouldBeNull();
    }
}
