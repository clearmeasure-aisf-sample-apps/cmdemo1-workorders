using System.ComponentModel;
using System.Runtime.ExceptionServices;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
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
        [Description("Optional status filter (Draft, Assigned, InProgress, Complete)")] string? status = null,
        [Description("Optional creator username filter")] string? creatorUsername = null,
        [Description("Optional assignee username filter")] string? assigneeUsername = null)
    {
        var query = await new WorkOrderListFilter(status, creatorUsername, assigneeUsername).ToQueryAsync(bus);
        return query == null ? "[]" : WorkOrderJson.Summaries(await bus.Send(query));
    }

    public static async Task<string> GetWorkOrder(
        IBus bus,
        [Description("The work order number")] string workOrderNumber)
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
        [Description("Title of the work order")] string title,
        [Description("Description of the work order")] string description,
        [Description("Username of the employee creating the work order")] string creatorUsername,
        [Description("Optional room number or location for the work order")] string? roomNumber = null,
        [Description("Optional due date as yyyy-MM-dd")] string? dueDate = null,
        [Description("Optional instructions for the work order")] string? instructions = null,
        [Description("Optional priority: Low, Medium (default), High; case-insensitive")] string? priority = null,
        string? building = null)
    {
        var arguments = new NewWorkOrderArguments
        {
            Title = title,
            Description = description,
            RoomNumber = roomNumber,
            DueDate = dueDate,
            Instructions = instructions,
            Priority = priority,
            Building = building
        };
        return await CreateAsync(bus, numberGenerator, creatorUsername, arguments);
    }

    private static async Task<string> CreateAsync(
        IBus bus, IWorkOrderNumberGenerator numberGenerator, string creatorUsername, NewWorkOrderArguments arguments)
    {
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
        [Description("Username of the employee creating the work orders (logged-in user)")] string creatorUsername,
        [Description("Username of the assignee (e.g. gwillie)")] string assigneeUsername,
        [Description("Title for each work order")] string title,
        [Description("Description for each work order")] string description,
        [Description("Optional comma-separated due dates as yyyy-MM-dd")] string? dueDates = null,
        [Description("When dueDates is omitted, number of consecutive Chicago Saturdays to schedule (default 10)")] int saturdayCount = 10)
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
            return FormatBatchError(ex);
        }
    }

    private static string FormatBatchError(Exception ex)
    {
        if (ex is FeatureDisabledException)
        {
            ExceptionDispatchInfo.Throw(ex);
        }

        return $"Error creating dated work orders: {ex.Message}";
    }

    public static async Task<string> SaveWorkOrder(
        IBus bus,
        [Description("The work order number")] string workOrderNumber,
        [Description("Username of the employee executing the save (must be the creator)")] string executingUsername,
        [Description("Optional title patch")] string? title = null,
        [Description("Optional description patch")] string? description = null,
        [Description("Optional instructions patch")] string? instructions = null,
        [Description("Optional room number patch")] string? roomNumber = null,
        [Description("Optional due date patch as yyyy-MM-dd; empty clears")] string? dueDate = null)
    {
        var patch = new SaveWorkOrderPatch
        {
            Title = title,
            Description = description,
            Instructions = instructions,
            RoomNumber = new RoomNumberPatch(roomNumber),
            DueDate = new DueDatePatch(dueDate)
        };
        var (context, error) = await WorkOrderRequestContext.LoadForEditAsync(bus, workOrderNumber, executingUsername);
        error ??= patch.ErrorFor(context!.WorkOrder, context.ExecutingUser);
        return error ?? WorkOrderJson.Detail((await bus.Send(patch.ApplyAsSave(context!))).WorkOrder);
    }

    public static async Task<string> UpdateWorkOrder(
        IBus bus,
        [Description("The work order number")] string workOrderNumber,
        [Description("Username of the employee executing the update (must be the creator)")] string executingUsername,
        [Description("Optional priority: Low, Medium, High; case-insensitive")] string? priority = null,
        string? building = null,
        [Description("Optional room number; empty clears")] string? roomNumber = null,
        [Description("Optional due date as yyyy-MM-dd; empty clears")] string? dueDate = null)
    {
        var patch = new UpdateWorkOrderPatch(priority, building, new RoomNumberPatch(roomNumber), new DueDatePatch(dueDate));
        var (context, error) = await WorkOrderRequestContext.LoadForEditAsync(bus, workOrderNumber, executingUsername);
        error ??= patch.ErrorFor(context!.WorkOrder, context.ExecutingUser);
        return error ?? WorkOrderJson.Detail((await bus.Send(patch.ApplyAsSave(context!))).WorkOrder);
    }

    public static Task<string> ExecuteWorkOrderCommand(
        IBus bus,
        [Description("The work order number")] string workOrderNumber,
        [Description("The command name (e.g., DraftToAssignedCommand)")] string commandName,
        [Description("Username of the employee executing the command")] string executingUsername,
        [Description("Username of the employee to assign the work order to (required for DraftToAssignedCommand)")] string? assigneeUsername = null,
        string? reason = null) =>
        WorkOrderCommandExecutor.ExecuteCommandAsync(bus, new WorkOrderCommandRequest
        {
            WorkOrderNumber = workOrderNumber,
            CommandName = commandName,
            ExecutingUsername = executingUsername,
            AssigneeUsername = assigneeUsername,
            Reason = reason
        });

    public static async Task<string> ListWorkOrderAttachments(
        IBus bus,
        [Description("The work order number")] string workOrderNumber)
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
