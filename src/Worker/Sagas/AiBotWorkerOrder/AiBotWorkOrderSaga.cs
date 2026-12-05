using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using Microsoft.Extensions.AI;
using Worker.Sagas.AiBotWorkerOrder.Commands;
using Worker.Sagas.AiBotWorkerOrder.Events;

namespace Worker.Sagas.AiBotWorkerOrder;

public class AiBotWorkOrderSaga(IBus bus, ChatClientFactory chatClientFactory, ILogger<AiBotWorkOrderSaga>? logger = null) : Saga<AiBotWorkOrderSagaState>,
    IAmStartedByMessages<StartAiBotWorkOrderSagaCommand>,
    IHandleMessages<AiBotStartedWorkOrderEvent>,
    IHandleMessages<AiBotUpdatedWorkerOrderEvent>,
    IHandleMessages<AiBotCompletedWorkOrderEvent>
{

    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<AiBotWorkOrderSagaState> mapper)
    {
        mapper.MapSaga(state => state.SagaId)
            .ToMessage<StartAiBotWorkOrderSagaCommand>(command => command.SagaId)
            .ToMessage<AiBotStartedWorkOrderEvent>(@event => @event.SagaId)
            .ToMessage<AiBotUpdatedWorkerOrderEvent>(@event => @event.SagaId)
            .ToMessage<AiBotCompletedWorkOrderEvent>(@event => @event.SagaId);
    }

    public async Task Handle(StartAiBotWorkOrderSagaCommand message, IMessageHandlerContext context)
    {
        Data.SagaId = message.SagaId;
        Data.WorkOrderNumber = message.WorkOrderNumber;

        var workOrder = await LoadWorkOrderIfBotEnabledAsync(Data.WorkOrderNumber);

        if (workOrder?.Assignee is null)
        {
            MarkAsComplete();
            return;
        }

        Data.WorkOrder = workOrder;

        var command = new AssignedToInProgressCommand(Data.WorkOrder, Data.WorkOrder.Assignee);
        var commandResult = await bus.Send(command);
        Data.WorkOrder = commandResult.WorkOrder;

        var @event = new AiBotStartedWorkOrderEvent(Data.SagaId);
        await context.Publish(@event);
    }

    private async Task<WorkOrder?> LoadWorkOrderIfBotEnabledAsync(string workOrderNumber) =>
        await IsBotEnabledAsync()
            ? await bus.Send(new WorkOrderByNumberQuery(workOrderNumber))
            : null;

    private async Task<bool> IsBotEnabledAsync()
    {
        var result = await bus.Send(new FeatureFlagsQuery());
        return FeatureFlagCatalog.IsEnabledInMap(result.Flags, FeatureFlagNames.AiBotWorker);
    }

    public async Task Handle(AiBotStartedWorkOrderEvent @event, IMessageHandlerContext context)
    {
        if (!await TryRestoreWorkOrderAsync())
        {
            MarkAsComplete();
            return;
        }

        var workOrder = Data.WorkOrder;
        var prompt = BuildPrompt(workOrder);
        logger?.LogInformation("AI Bot prompt: {Prompt}", prompt);

        var chatMessages = new List<ChatMessage>()
        {
            new(ChatRole.User, prompt)
        };

        var chatClient = await chatClientFactory.GetChatClient();
        var chatResponse = await chatClient.GetResponseAsync(chatMessages, cancellationToken: context.CancellationToken);
        logger?.LogInformation("AI Bot response: {Response}", chatResponse.Messages.Last().Text);

        Data.WorkOrder.Description = WorkOrder.TruncateDescription(
            $"{workOrder.Description}{Environment.NewLine}{Environment.NewLine}AI Bot: {chatResponse.Messages.Last().Text}");

        await context.Publish(new AiBotUpdatedWorkerOrderEvent(Data.SagaId));
    }

    /// <summary>
    /// Crash recovery (bug #5): saga state can come back from persistence without its work order, even though
    /// the property is declared non-null. Reloads it by number; false when it cannot be reloaded.
    /// </summary>
    private async Task<bool> TryRestoreWorkOrderAsync()
    {
        if (HasWorkOrderState())
        {
            return true;
        }

        Data.WorkOrder = (await LoadWorkOrderIfBotEnabledAsync(Data.WorkOrderNumber))!;
        var restored = HasWorkOrderState();
        logger?.LogWarning("Saga resumed with missing WorkOrder state; reload {Outcome}", RestoreOutcome(restored));
        return restored;
    }

    // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract -- persisted saga state can be null despite the annotation
    private bool HasWorkOrderState() => Data.WorkOrder is not null;

    private static string RestoreOutcome(bool restored) => restored ? "succeeded" : "failed, marking as complete";

    private static string BuildPrompt(WorkOrder workOrder) => $"""
        You are a work order assistant. Review the work order details and provide a brief summary of the issue and any recommendations.

        Work Order Number: {workOrder.Number}
        Title: {workOrder.Title}
        Description: {workOrder.Description}
        Assignee: {OrUnassigned(DisplayNameOf(workOrder.Assignee))}

        Provide a concise summary of the issue and any recommendations for resolution.
        """;

    private static string? DisplayNameOf(Employee? assignee) => assignee?.DisplayName;

    private static string OrUnassigned(string? displayName) => displayName ?? "unassigned";

    public async Task Handle(AiBotUpdatedWorkerOrderEvent @event, IMessageHandlerContext context)
    {
        var command = new InProgressToCompleteCommand(Data.WorkOrder, Data.WorkOrder.Assignee!);
        var commandResult = await bus.Send(command);
        Data.WorkOrder = commandResult.WorkOrder;

        var completedEvent = new AiBotCompletedWorkOrderEvent(Data.SagaId);
        await context.Publish(completedEvent);
    }

    public Task Handle(AiBotCompletedWorkOrderEvent @event, IMessageHandlerContext context)
    {
        MarkAsComplete();
        return Task.CompletedTask;
    }
}




