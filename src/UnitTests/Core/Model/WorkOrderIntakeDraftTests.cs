using ClearMeasure.Bootcamp.Core.Model.Intake;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderIntakeDraftTests
{
    private static readonly string[] Assignees = ["", "nick", "jpalermo"];

    [TestCase("Short", 10, "Short")]
    [TestCase("Exactly ten", 11, "Exactly ten")]
    [TestCase("A title that is too long", 7, "A title")]
    public void TitleWithin_CutsOnlyWhatIsLongerThanTheLimit(string title, int maxLength, string expected)
    {
        Draft(title: title).TitleWithin(maxLength).ShouldBe(expected);
    }

    [TestCase("12", "7", "12")]
    [TestCase(null, "7", "7")]
    [TestCase(null, null, null)]
    public void RoomOr_PrefersTheDraftsRoom(string? room, string? current, string? expected)
    {
        Draft(room: room).RoomOr(current).ShouldBe(expected);
    }

    [TestCase("NICK", "nick")]
    [TestCase("jpalermo", "jpalermo")]
    [TestCase("stranger", "kept")]
    [TestCase("", "kept")]
    [TestCase(null, "kept")]
    public void AssigneeIn_SelectsTheMatchingEntryOrKeepsTheCurrentOne(string? asked, string expected)
    {
        Draft(assignee: asked).AssigneeIn(Assignees, "kept").ShouldBe(expected);
    }

    private static WorkOrderIntakeDraft Draft(string title = "Leaking sink", string? room = null, string? assignee = null) =>
        new() { Title = title, Description = "The sink leaks.", RoomNumber = room, AssigneeUserName = assignee, Category = "Plumbing" };
}
