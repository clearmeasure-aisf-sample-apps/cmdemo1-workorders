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
    /// The eight work-order tools to register, in registration order: method, name, description, and any
    /// limit-bearing parameter descriptions.
    /// </summary>
    private static readonly ToolRegistration[] Tools =
    [
        new(WorkOrderTools.ListWorkOrders, "list-work-orders",
            "Lists all work orders, optionally filtered by status, creator username, and assignee username. Valid statuses: Draft, Assigned, InProgress, Complete.", []),
        new(WorkOrderTools.GetWorkOrder, "get-work-order",
            "Retrieves a single work order by its number, including full details.", []),
        new(WorkOrderTools.CreateWorkOrder, "create-work-order", WorkOrderFieldRules.CreateWorkOrderToolDescription,
            [("building", WorkOrderFieldRules.BuildingParameterDescription)]),
        new(WorkOrderTools.CreateDatedWorkOrders, "create-dated-work-orders",
            "Creates multiple dated assigned work orders in ONE transaction. Use this for scheduling (e.g. next N Saturdays). Looks up the assignee first; if missing, creates nothing. Pass dueDates as comma-separated yyyy-MM-dd values, or omit dueDates and set saturdayCount to create consecutive Saturdays in America/Chicago starting with the coming Saturday.", []),
        new(WorkOrderTools.SaveWorkOrder, "save-work-order",
            "Saves title, description, instructions, room, and due date on an existing draft work order without changing status. Requires the work order number and executing username (the creator). Optional patches: omit a field to leave it unchanged; empty description/instructions/room persists empty; empty due date clears. Use update-work-order to change priority, building, room, and due date together on existing work orders.", []),
        new(WorkOrderTools.UpdateWorkOrder, "update-work-order", WorkOrderFieldRules.UpdateWorkOrderToolDescription,
            [("building", WorkOrderFieldRules.BuildingParameterClearDescription)]),
        new(WorkOrderTools.ExecuteWorkOrderCommand, "execute-work-order-command", WorkOrderFieldRules.ExecuteWorkOrderCommandToolDescription,
            [("reason", WorkOrderFieldRules.ShelveReasonParameterDescription)]),
        new(WorkOrderTools.ListWorkOrderAttachments, "list-work-order-attachments",
            "Lists all attachment metadata for a given work order by its number.", []),
    ];

    private sealed record ToolRegistration(
        Delegate Method, string Name, string Description, (string Parameter, string Description)[] ParameterDescriptions);

    /// <summary>
    /// Registers the eight work-order MCP tools on <paramref name="builder"/>, preserving each tool's name and description.
    /// Limit-bearing descriptions come from <see cref="WorkOrderFieldRules"/>; the rest keep their literal text.
    /// Each tool is registered as a DI singleton built from the root <see cref="IServiceProvider"/> so the SDK
    /// resolves the tool method's service parameters (bus, number generator, clock) instead of exposing them as arguments.
    /// </summary>
    public static IMcpServerBuilder RegisterWorkOrderTools(this IMcpServerBuilder builder)
    {
        foreach (var tool in Tools)
        {
            var t = tool;
            builder.Services.AddSingleton(sp => McpServerTool.Create(t.Method,
                CreateOptions(sp, t.Name, t.Description, t.ParameterDescriptions)));
        }
        return builder;
    }

    /// <summary>
    /// Returns the supplied description for <paramref name="parameter"/>'s name, or null when the name is null
    /// or no description was supplied; the literal <c>[Description]</c> attributes on <see cref="WorkOrderTools"/>
    /// then apply.
    /// </summary>
    private static string? GetParameterDescription(IReadOnlyDictionary<string, string> byName, string? parameter)
    {
        if (parameter is null) return null;
        return byName.GetValueOrDefault(parameter);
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
                ParameterDescriptionProvider = p => GetParameterDescription(byName, p.Name)
            }
        };
    }
}
