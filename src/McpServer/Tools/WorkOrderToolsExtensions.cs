using ClearMeasure.Bootcamp.Core.Model;
using Microsoft.Extensions.AI;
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
    /// Each tool is registered as a DI singleton built from the root <see cref="IServiceProvider"/> so the SDK
    /// resolves the tool method's service parameters (bus, number generator, clock) instead of exposing them as arguments.
    /// </summary>
    public static IMcpServerBuilder RegisterWorkOrderTools(this IMcpServerBuilder builder)
    {
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.ListWorkOrders,
            CreateOptions(sp, "list-work-orders",
                "Lists all work orders, optionally filtered by status, creator username, and assignee username. Valid statuses: Draft, Assigned, InProgress, Complete.")));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.GetWorkOrder,
            CreateOptions(sp, "get-work-order",
                "Retrieves a single work order by its number, including full details.")));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.CreateWorkOrder,
            CreateOptions(sp, "create-work-order", WorkOrderFieldRules.CreateWorkOrderToolDescription,
                ("building", WorkOrderFieldRules.BuildingParameterDescription))));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.CreateDatedWorkOrders,
            CreateOptions(sp, "create-dated-work-orders",
                "Creates multiple dated assigned work orders in ONE transaction. Use this for scheduling (e.g. next N Saturdays). Looks up the assignee first; if missing, creates nothing. Pass dueDates as comma-separated yyyy-MM-dd values, or omit dueDates and set saturdayCount to create consecutive Saturdays in America/Chicago starting with the coming Saturday.")));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.SaveWorkOrder,
            CreateOptions(sp, "save-work-order",
                "Saves title, description, instructions, room, and due date on an existing draft work order without changing status. Requires the work order number and executing username (the creator). Optional patches: omit a field to leave it unchanged; empty description/instructions/room persists empty; empty due date clears. Use update-work-order to change priority, building, room, and due date together on existing work orders.")));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.UpdateWorkOrder,
            CreateOptions(sp, "update-work-order", WorkOrderFieldRules.UpdateWorkOrderToolDescription,
                ("building", WorkOrderFieldRules.BuildingParameterClearDescription))));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.ExecuteWorkOrderCommand,
            CreateOptions(sp, "execute-work-order-command", WorkOrderFieldRules.ExecuteWorkOrderCommandToolDescription,
                ("reason", WorkOrderFieldRules.ShelveReasonParameterDescription))));
        builder.Services.AddSingleton(sp => McpServerTool.Create(WorkOrderTools.ListWorkOrderAttachments,
            CreateOptions(sp, "list-work-order-attachments",
                "Lists all attachment metadata for a given work order by its number.")));
        return builder;
    }

    /// <summary>
    /// Builds the create options for one tool, wiring the root <see cref="IServiceProvider"/> so the SDK treats
    /// the method's service parameters as services. Literal parameter descriptions stay as <c>[Description]</c>
    /// attributes on <see cref="WorkOrderTools"/>; the limit-bearing ones, which cannot be attribute constants, are
    /// supplied here by parameter name.
    /// </summary>
    private static McpServerToolCreateOptions CreateOptions(
        IServiceProvider services, string name, string description, params (string Parameter, string Description)[] parameterDescriptions)
    {
        var byName = parameterDescriptions.ToDictionary(p => p.Parameter, p => p.Description);
        return new McpServerToolCreateOptions
        {
            Services = services,
            Name = name,
            Description = description,
            SchemaCreateOptions = new AIJsonSchemaCreateOptions
            {
                ParameterDescriptionProvider = p => p.Name is { } n && byName.TryGetValue(n, out var d) ? d : null
            }
        };
    }
}
