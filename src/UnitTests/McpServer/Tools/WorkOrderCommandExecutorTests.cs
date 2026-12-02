using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.McpServer.Tools.Arguments;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer.Tools;

/// <summary>
/// The MCP execute-work-order-command path: which Core state command reaches the bus, and which message the
/// executor answers with instead of reaching it.
/// </summary>
[TestFixture]
public class WorkOrderCommandExecutorTests
{
    private const string Begin = "AssignedToInProgressCommand";
    private const string Complete = "InProgressToCompleteCommand";
    private const string Stamp = "2026-10-14T18:00:00";

    [TestCase(null)]
    [TestCase("   ")]
    public async Task ShouldRefuseShelve_WhenTheReasonIsMissing(string? reason)
    {
        var bus = GivenDraft();

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(InProgressToAssignedCommand.Name, reason: reason));

        result.ShouldBe(WorkOrderReasonRule.McpRequiredMessage);
        bus.SentRequests.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseShelve_WhenTheReasonIsLongerThanTheMaximum()
    {
        var bus = GivenDraft();
        var tooLong = new string('r', InProgressToAssignedCommand.ReasonMaxLength + 1);

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(InProgressToAssignedCommand.Name, reason: tooLong));

        result.ShouldBe(WorkOrderReasonRule.Message);
        bus.SentRequests.ShouldBeEmpty();
    }

    [TestCase("NotACommand")]
    [TestCase("Resume")]
    [TestCase("InProgressToWaitingOnVendorCommand")]
    public async Task ShouldListTheAvailableCommands_WhenTheCommandIsNotExposedToMcp(string commandName)
    {
        var bus = GivenDraft();

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(bus, Command(commandName));

        result.ShouldStartWith($"Unknown command '{commandName}'.");
        result.ShouldContain(WorkOrderCommandRequest.DraftToAssigned);
        bus.SentRequests.ShouldNotContain(request => request is StateCommandBase);
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task ShouldRequireAnAssigneeUsername_WhenTheAssignCommandGivesNone(string? assigneeUsername)
    {
        var bus = GivenDraft();

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(WorkOrderCommandRequest.DraftToAssigned, assigneeUsername: assigneeUsername));

        result.ShouldBe("DraftToAssignedCommand requires an assigneeUsername parameter.");
        bus.SentRequests.ShouldNotContain(request => request is StateCommandBase);
    }

    [Test]
    public async Task ShouldExplainTheAssigneeWasNotFound_WhenTheUsernameIsUnknown()
    {
        var bus = GivenDraft();

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(WorkOrderCommandRequest.DraftToAssigned, assigneeUsername: "ghost"));

        result.ShouldBe("Assignee with username 'ghost' not found.");
        bus.SentRequests.ShouldNotContain(request => request is StateCommandBase);
    }

    [Test]
    public async Task ShouldExplainTheRequiredStatus_WhenTheWorkOrderIsNotInTheBeginStatus()
    {
        var bus = GivenDraft();

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(bus, Command(Begin));

        result.ShouldBe("Command 'AssignedToInProgressCommand' cannot be executed. " +
                         "Work order is in 'Draft' status but the command requires 'Assigned' status.");
    }

    [Test]
    public async Task ShouldRefuseTheCommand_WhenTheExecutingUserIsNotTheAssignee()
    {
        var assignee = WorkOrderToolMother.OtherEmployee();
        var bus = GivenInProgressWorkAssignedTo(assignee);

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(bus, Command(Begin, "jsmith"));

        result.ShouldStartWith("Command 'AssignedToInProgressCommand' cannot be executed.");
        bus.SentRequests.ShouldNotContain(request => request is StateCommandBase);
    }

    [Test]
    public async Task ShouldSendTheAssignCommandWithTheResolvedAssignee_WhenTheDraftCreatorAssigns()
    {
        var creator = WorkOrderToolMother.Creator();
        var assignee = WorkOrderToolMother.OtherEmployee();
        var bus = new StubToolBus().With(WorkOrderToolMother.Draft(creator)).With(assignee);

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(WorkOrderCommandRequest.DraftToAssigned, creator.UserName, assignee.UserName));

        var sent = bus.SentRequests.OfType<DraftToAssignedCommand>().Single();
        sent.CurrentUser.ShouldBe(creator);
        sent.WorkOrder.Assignee.ShouldBe(assignee);
        var detail = WorkOrderDetail.Of(result);
        detail.Status.ShouldBe("Assigned");
        detail.AssigneeUsername.ShouldBe(assignee.UserName);
        detail.AssignedDate.ShouldStartWith(Stamp);
        detail.CompletedDate.ShouldBeNull();
    }

    [TestCase("Shelve")]
    [TestCase("InProgressToAssignedCommand")]
    public async Task ShouldSendTheTrimmedReason_WhenTheAssigneeShelvesInProgressWork(string commandName)
    {
        var assignee = WorkOrderToolMother.OtherEmployee();
        var bus = GivenInProgressWorkAssignedTo(assignee);

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(commandName, assignee.UserName, reason: "  Waiting on parts  "));

        bus.SentRequests.OfType<InProgressToAssignedCommand>().Single().Reason.ShouldBe("Waiting on parts");
        var detail = WorkOrderDetail.Of(result);
        detail.Status.ShouldBe("Assigned");
        detail.AssigneeUsername.ShouldBe(assignee.UserName);
        detail.CompletedDate.ShouldBeNull();
    }

    [Test]
    public async Task ShouldStampTheCompletedDate_WhenTheAssigneeCompletesInProgressWork()
    {
        var assignee = WorkOrderToolMother.OtherEmployee();
        var bus = GivenInProgressWorkAssignedTo(assignee);

        var result = await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(Complete, assignee.UserName));

        bus.SentRequests.OfType<InProgressToCompleteCommand>().Single();
        var detail = WorkOrderDetail.Of(result);
        detail.Status.ShouldBe("Complete");
        detail.CompletedDate.ShouldStartWith(Stamp);
    }

    [Test]
    public async Task ShouldNotResolveAnAssignee_WhenTheCommandIsNotTheAssignCommand()
    {
        var assignee = WorkOrderToolMother.OtherEmployee();
        var bus = GivenInProgressWorkAssignedTo(assignee);

        await WorkOrderCommandExecutor.ExecuteCommandAsync(
            bus, Command(Complete, assignee.UserName, assigneeUsername: "jsmith"));

        bus.SentRequests.OfType<DraftToAssignedCommand>().ShouldBeEmpty();
    }

    private static StubToolBus GivenDraft() =>
        new StubToolBus().With(WorkOrderToolMother.Draft(WorkOrderToolMother.Creator()));

    private static StubToolBus GivenInProgressWorkAssignedTo(Employee assignee)
    {
        var inProgress = WorkOrderToolMother.Assigned(WorkOrderToolMother.Creator());
        inProgress.ChangeStatus(WorkOrderStatus.InProgress);
        inProgress.Assignee = assignee;
        return new StubToolBus().With(inProgress).With(assignee);
    }

    private static WorkOrderCommandRequest Command(
        string commandName,
        string executingUsername = "jsmith",
        string? assigneeUsername = null,
        string? reason = null) =>
        new()
        {
            WorkOrderNumber = "WO-1",
            CommandName = commandName,
            ExecutingUsername = executingUsername,
            AssigneeUsername = assigneeUsername,
            Reason = reason
        };

    /// <summary>The fields of the detail JSON the executor answers with; a missing or null property is null.</summary>
    private sealed record WorkOrderDetail
    {
        public string? Number { get; init; }

        public string? Status { get; init; }

        public string? AssigneeUsername { get; init; }

        public string? AssignedDate { get; init; }

        public string? CompletedDate { get; init; }

        public static WorkOrderDetail Of(string json)
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            return new WorkOrderDetail
            {
                Number = Text(root, "Number"),
                Status = Text(root, "Status"),
                AssigneeUsername = Text(root, "AssigneeUsername"),
                AssignedDate = Text(root, "AssignedDate"),
                CompletedDate = Text(root, "CompletedDate")
            };
        }

        private static string? Text(JsonElement root, string property) =>
            root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }
}
