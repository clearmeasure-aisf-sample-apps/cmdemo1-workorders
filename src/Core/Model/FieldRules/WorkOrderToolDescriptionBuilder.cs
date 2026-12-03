using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Builds the MCP tool and parameter description strings with the embedded limits interpolated from
/// their single-sourced rule values (<see cref="WorkOrderBuildingRule.MaxLength"/> and
/// <see cref="InProgressToAssignedCommand.ReasonMaxLength"/>). The outputs initialize the
/// <c>WorkOrderFieldRules</c> description members; the characterization and limit-embedding tests
/// pin them to the same digits.
/// </summary>
public static class WorkOrderToolDescriptionBuilder
{
    /// <summary>MCP create-work-order tool description; building limit from <see cref="WorkOrderBuildingRule.MaxLength"/>.</summary>
    public static string CreateWorkOrderTool() =>
        $"Creates a new draft work order. Requires a title, description, and the username of the creator. Optionally accepts a room number, due date (yyyy-MM-dd), and instructions. Priority values: Low, Medium (default), High (case-insensitive). Building is a short name (max {WorkOrderBuildingRule.MaxLength} characters).";

    /// <summary>MCP building parameter description; limit from <see cref="WorkOrderBuildingRule.MaxLength"/>.</summary>
    public static string BuildingParameter() =>
        $"Optional building name; max {WorkOrderBuildingRule.MaxLength} characters";

    /// <summary>MCP building parameter description when empty clears the field; limit from <see cref="WorkOrderBuildingRule.MaxLength"/>.</summary>
    public static string BuildingParameterClear() =>
        $"Optional building name; max {WorkOrderBuildingRule.MaxLength} characters; empty clears";

    /// <summary>MCP update-work-order tool description; building limit from <see cref="WorkOrderBuildingRule.MaxLength"/>.</summary>
    public static string UpdateWorkOrderTool() =>
        $"Updates priority, building, room, and/or due date on an existing draft work order. Requires the work order number and executing username (the creator). Omitted fields are unchanged; empty building/room/due date clears those fields; empty priority is an error. Priority values: Low, Medium, High (case-insensitive). Building: max {WorkOrderBuildingRule.MaxLength} characters.";

    /// <summary>MCP execute-work-order-command tool description; reason limit from <see cref="InProgressToAssignedCommand.ReasonMaxLength"/>.</summary>
    public static string ExecuteWorkOrderCommandTool() =>
        $"Executes a state command on a work order. Available commands: DraftToAssignedCommand (requires assigneeUsername), AssignedToInProgressCommand, InProgressToAssignedCommand, Shelve, InProgressToCompleteCommand, AssignedToCancelledCommand. Shelve and InProgressToAssignedCommand require a reason of at most {InProgressToAssignedCommand.ReasonMaxLength} characters.";

    /// <summary>MCP shelve reason parameter description; limit from <see cref="InProgressToAssignedCommand.ReasonMaxLength"/>.</summary>
    public static string ShelveReasonParameter() =>
        $"Reason for shelving (required for Shelve and InProgressToAssignedCommand, at most {InProgressToAssignedCommand.ReasonMaxLength} characters)";
}
