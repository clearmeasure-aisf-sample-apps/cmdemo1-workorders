using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.McpServer.Tools.Arguments;

namespace ClearMeasure.Bootcamp.McpServer.Tools;

/// <summary>
/// The work-order MCP tools. Each tool's parameters are its MCP input schema; the tool turns them into an argument
/// object, sends the request through <see cref="IBus"/> and answers with <see cref="WorkOrderJson"/> or a message.
/// The tools are registered manually by <see cref="WorkOrderToolsExtensions.RegisterWorkOrderTools"/> because their
/// limit-bearing descriptions are builder-sourced (<see cref="WorkOrderFieldRules"/>) and no longer usable as attribute constants.
/// </summary>
public class WorkOrderTools
{
    public static async Task<string> ListWorkOrders(
        IBus bus,
        string? status = null,
        string? creatorUsername = null,
        string? assigneeUsername = null)
    {
        var query = await new WorkOrderListFilter(status, creatorUsername, assigneeUsername).ToQueryAsync(bus);
        return query == null ? "[]" : WorkOrderJson.Summaries(await bus.Send(query));
    }

    public static async Task<string> GetWorkOrder(
        IBus bus,
        string workOrderNumber)
    {
        if (string.IsNullOrWhiteSpace(workOrderNumber))
        {
            return NotFound(workOrderNumber);
        }

        var workOrder = await bus.Send(new WorkOrderByNumberQuery(workOrderNumber));
        return workOrder == null ? NotFound(workOrderNumber) : WorkOrderJson.Detail(workOrder);
    }

    public static async Task<string> CreateWorkOrder(
        IBus bus,
        IWorkOrderNumberGenerator numberGenerator,
        string title,
        string description,
        string creatorUsername,
        string? roomNumber = null,
        string? dueDate = null,
        string? instructions = null,
        string? priority = null,
        string? building = null)
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = title, Description = description, RoomNumber = roomNumber, DueDate = dueDate,
            Instructions = instructions, Priority = priority, Building = building
        };
        try
        {
            var creator = await EmployeeLookup.FindAsync(bus, creatorUsername);
            var error = creator == null ? $"Employee with username '{creatorUsername}' not found." : arguments.Error;
            return error ?? await SaveDraftAsync(bus, arguments.ToDraft(creator!, numberGenerator.GenerateNumber()));
        }
        catch (Exception ex)
        {
            return $"Error creating work order: {ex.Message}";
        }
    }

    public static async Task<string> CreateDatedWorkOrders(
        IBus bus,
        TimeProvider timeProvider,
        string creatorUsername,
        string assigneeUsername,
        string title,
        string description,
        string? dueDates = null,
        int saturdayCount = 10)
    {
        try
        {
            var (dates, resolveError) = DatedWorkOrderScheduling.ResolveDueDates(timeProvider, dueDates, saturdayCount);
            var error = resolveError ?? NewWorkOrderArguments.DescriptionError(description);
            return error ?? DatedWorkOrderScheduling.FormatResult(await bus.Send(
                new CreateDatedWorkOrdersCommand(creatorUsername, assigneeUsername, title, description, dates)));
        }
        catch (Exception ex)
        {
            return $"Error creating dated work orders: {ex.Message}";
        }
    }

    public static async Task<string> SaveWorkOrder(
        IBus bus,
        string workOrderNumber,
        string executingUsername,
        string? title = null,
        string? description = null,
        string? instructions = null,
        string? roomNumber = null,
        string? dueDate = null)
    {
        var patch = new SaveWorkOrderPatch
        {
            Title = title, Description = description, Instructions = instructions,
            RoomNumber = new RoomNumberPatch(roomNumber), DueDate = new DueDatePatch(dueDate)
        };
        var (context, error) = await WorkOrderRequestContext.LoadForEditAsync(bus, workOrderNumber, executingUsername);
        error ??= patch.ErrorFor(context!.WorkOrder, context.ExecutingUser);
        return error ?? WorkOrderJson.Detail((await bus.Send(patch.ApplyAsSave(context!))).WorkOrder);
    }

    public static async Task<string> UpdateWorkOrder(
        IBus bus,
        string workOrderNumber,
        string executingUsername,
        string? priority = null,
        string? building = null,
        string? roomNumber = null,
        string? dueDate = null)
    {
        var patch = new UpdateWorkOrderPatch(priority, building, new RoomNumberPatch(roomNumber), new DueDatePatch(dueDate));
        var (context, error) = await WorkOrderRequestContext.LoadForEditAsync(bus, workOrderNumber, executingUsername);
        error ??= patch.ErrorFor(context!.WorkOrder, context.ExecutingUser);
        return error ?? WorkOrderJson.Detail((await bus.Send(patch.ApplyAsSave(context!))).WorkOrder);
    }

    public static Task<string> ExecuteWorkOrderCommand(
        IBus bus,
        string workOrderNumber,
        string commandName,
        string executingUsername,
        string? assigneeUsername = null,
        string? reason = null) =>
        WorkOrderCommandExecutor.ExecuteCommandAsync(bus, new WorkOrderCommandRequest
        {
            WorkOrderNumber = workOrderNumber, CommandName = commandName, ExecutingUsername = executingUsername,
            AssigneeUsername = assigneeUsername, Reason = reason
        });

    public static async Task<string> ListWorkOrderAttachments(
        IBus bus,
        string workOrderNumber)
    {
        if (string.IsNullOrWhiteSpace(workOrderNumber))
        {
            return NotFound(workOrderNumber);
        }

        var workOrder = await bus.Send(new WorkOrderByNumberQuery(workOrderNumber));
        return workOrder == null
            ? NotFound(workOrderNumber)
            : WorkOrderJson.Attachments(await bus.Send(new WorkOrderAttachmentsQuery(workOrder.Id)));
    }

    private static async Task<string> SaveDraftAsync(IBus bus, WorkOrder draft) =>
        WorkOrderJson.Detail((await bus.Send(new SaveDraftCommand(draft, draft.Creator!))).WorkOrder);

    private static string NotFound(string workOrderNumber) => $"No work order found with number '{workOrderNumber}'.";
}
