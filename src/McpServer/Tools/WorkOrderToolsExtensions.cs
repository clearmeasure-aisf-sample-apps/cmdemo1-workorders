using ClearMeasure.Bootcamp.Core.Model;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ClearMeasure.Bootcamp.McpServer.Tools;

/// <summary>
/// Registers the work-order MCP tools on the server builder via manual <see cref="McpServerTool"/> registration.
/// The limit-bearing tool descriptions are builder-sourced (<see cref="WorkOrderFieldRules"/>) and no longer usable
/// as attribute constants, so the tools are created explicitly instead of discovered through
/// <c>[McpServerToolType]</c>/<c>[McpServerTool]</c>.
/// </summary>
public static class WorkOrderToolsExtensions
{
    /// <summary>
    /// Registers the eight work-order MCP tools on <paramref name="builder"/>, preserving each tool's name and description.
    /// Limit-bearing descriptions come from <see cref="WorkOrderFieldRules"/>; the rest keep their literal text.
    /// </summary>
    public static IMcpServerBuilder RegisterWorkOrderTools(this IMcpServerBuilder builder)
    {
        var tools = new List<McpServerTool>
        {
            Tool("list-work-orders",
                "Lists all work orders, optionally filtered by status, creator username, and assignee username. Valid statuses: Draft, Assigned, InProgress, Complete.",
                WorkOrderTools.ListWorkOrders),
            Tool("get-work-order",
                "Retrieves a single work order by its number, including full details.",
                WorkOrderTools.GetWorkOrder),
            Tool("create-work-order", WorkOrderFieldRules.CreateWorkOrderToolDescription, WorkOrderTools.CreateWorkOrder,
                ("building", WorkOrderFieldRules.BuildingParameterDescription)),
            Tool("create-dated-work-orders",
                "Creates multiple dated assigned work orders in ONE transaction. Use this for scheduling (e.g. next N Saturdays). Looks up the assignee first; if missing, creates nothing. Pass dueDates as comma-separated yyyy-MM-dd values, or omit dueDates and set saturdayCount to create consecutive Saturdays in America/Chicago starting with the coming Saturday.",
                WorkOrderTools.CreateDatedWorkOrders),
            Tool("save-work-order",
                "Saves title, description, instructions, room, and due date on an existing draft work order without changing status. Requires the work order number and executing username (the creator). Optional patches: omit a field to leave it unchanged; empty description/instructions/room persists empty; empty due date clears. Use update-work-order to change priority, building, room, and due date together on existing work orders.",
                WorkOrderTools.SaveWorkOrder),
            Tool("update-work-order", WorkOrderFieldRules.UpdateWorkOrderToolDescription, WorkOrderTools.UpdateWorkOrder,
                ("building", WorkOrderFieldRules.BuildingParameterClearDescription)),
            Tool("execute-work-order-command", WorkOrderFieldRules.ExecuteWorkOrderCommandToolDescription, WorkOrderTools.ExecuteWorkOrderCommand,
                ("reason", WorkOrderFieldRules.ShelveReasonParameterDescription)),
            Tool("list-work-order-attachments",
                "Lists all attachment metadata for a given work order by its number.",
                WorkOrderTools.ListWorkOrderAttachments),
        };
        return builder.WithTools(tools);
    }

    /// <summary>
    /// Creates one tool. Literal parameter descriptions stay as <c>[Description]</c> attributes on
    /// <see cref="WorkOrderTools"/>; the limit-bearing ones, which cannot be attribute constants, are supplied
    /// here by parameter name.
    /// </summary>
    private static McpServerTool Tool(
        string name, string description, Delegate method, params (string Parameter, string Description)[] parameterDescriptions)
    {
        var byName = parameterDescriptions.ToDictionary(p => p.Parameter, p => p.Description);
        return McpServerTool.Create(method, new McpServerToolCreateOptions
        {
            Name = name,
            Description = description,
            SchemaCreateOptions = new AIJsonSchemaCreateOptions
            {
                ParameterDescriptionProvider = p => p.Name is { } n && byName.TryGetValue(n, out var d) ? d : null
            }
        });
    }
}
