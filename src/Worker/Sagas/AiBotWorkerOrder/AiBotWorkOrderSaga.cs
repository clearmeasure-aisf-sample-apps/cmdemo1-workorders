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
        if (!await HasWorkOrderStateAsync())
        {
            MarkAsComplete();
            return;
        }

        var workOrder = Data.WorkOrder;
        var prompt = BuildPrompt(workOrder);
        LogPrompt(prompt);

        var chatMessages = new List<ChatMessage>()
        {
            new(ChatRole.User, prompt)
        };

        var chatClient = await chatClientFactory.GetChatClient();
        var chatResponse = await chatClient.GetResponseAsync(chatMessages, cancellationToken: context.CancellationToken);
        LogResponse(chatResponse.Messages.Last().Text);

        Data.WorkOrder.Description = WorkOrder.TruncateDescription(
            $"{workOrder.Description}{Environment.NewLine}{Environment.NewLine}AI Bot: {chatResponse.Messages.Last().Text}");

        await context.Publish(new AiBotUpdatedWorkerOrderEvent(Data.SagaId));
    }

    /// <summary>
    /// Bug #5: a saga resumed after a crash can have lost its work order. Reload it by number; when that fails
    /// (bot disabled or the work order is gone) the caller completes the saga instead of crashing.
    /// </summary>
    private async Task<bool> HasWorkOrderStateAsync() =>
        IsPresent(Data.WorkOrder) || await TryReloadWorkOrderAsync();

    private static bool IsPresent(WorkOrder? workOrder) => workOrder is not null;

    private async Task<bool> TryReloadWorkOrderAsync()
    {
        var reloaded = await LoadWorkOrderIfBotEnabledAsync(Data.WorkOrderNumber);
        if (reloaded is null)
        {
            LogMissingState("reload failed, marking as complete");
            return false;
        }

        LogMissingState("reloaded from DB");
        Data.WorkOrder = reloaded;
        return true;
    }

    private void LogPrompt(string prompt) => logger?.LogInformation("AI Bot prompt: {Prompt}", prompt);

    private void LogResponse(string response) => logger?.LogInformation("AI Bot response: {Response}", response);

    private void LogMissingState(string outcome) =>
        logger?.LogWarning("Saga resumed with missing WorkOrder state; {Outcome}", outcome);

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




