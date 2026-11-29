using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// The length-adjacent work-order rules only: the MCP tool-description and parameter-description
/// consts, plus the building CSV wording that embeds a length limit. Required-field messages live in
/// <see cref="FieldRules.WorkOrderFieldMessages"/>; all other limit and over-length messages are read by
/// validators, the manage form, MCP tools and CSV import from the per-field rule value objects, so a
/// limit change stays in Core; characterization tests fail when a limit changes without updating the
/// matching message.
/// </summary>
public static class WorkOrderFieldRules
{
    /// <summary>
    /// CSV import wording for an over-long building (kept distinct from <see cref="WorkOrderBuildingRule.Message"/>).
    /// </summary>
    public const string BuildingMustBeAtMost = "Building must be at most 100 characters.";

    /// <summary>
    /// MCP create-work-order tool description. Used in an attribute, so it must stay a literal <c>const</c>;
    /// the embedded building limit is pinned to <see cref="WorkOrderBuildingRule.MaxLength"/>
    /// by <c>WorkOrderFieldRulesLimitEmbeddingTests</c>.
    /// </summary>
    public const string CreateWorkOrderToolDescription =
        "Creates a new draft work order. Requires a title, description, and the username of the creator. Optionally accepts a room number, due date (yyyy-MM-dd), and instructions. Priority values: Low, Medium (default), High (case-insensitive). Building is a short name (max 100 characters).";

    /// <summary>MCP building parameter description (const for attribute use; limit pinned by LimitEmbedding tests).</summary>
    public const string BuildingParameterDescription = "Optional building name; max 100 characters";

    /// <summary>MCP building parameter description when empty clears the field (const for attribute use).</summary>
    public const string BuildingParameterClearDescription =
        "Optional building name; max 100 characters; empty clears";

    /// <summary>MCP update-work-order tool description (const for attribute use; limit pinned by LimitEmbedding tests).</summary>
    public const string UpdateWorkOrderToolDescription =
        "Updates priority, building, room, and/or due date on an existing draft work order. Requires the work order number and executing username (the creator). Omitted fields are unchanged; empty building/room/due date clears those fields; empty priority is an error. Priority values: Low, Medium, High (case-insensitive). Building: max 100 characters.";

    /// <summary>MCP execute-work-order-command tool description (const for attribute use; limit pinned by LimitEmbedding tests).</summary>
    public const string ExecuteWorkOrderCommandToolDescription =
        "Executes a state command on a work order. Available commands: DraftToAssignedCommand (requires assigneeUsername), AssignedToInProgressCommand, InProgressToAssignedCommand, Shelve, InProgressToCompleteCommand, AssignedToCancelledCommand. Shelve and InProgressToAssignedCommand require a reason of at most 200 characters.";

    /// <summary>MCP shelve reason parameter description (const for attribute use; limit pinned by LimitEmbedding tests).</summary>
    public const string ShelveReasonParameterDescription =
        "Reason for shelving (required for Shelve and InProgressToAssignedCommand, at most 200 characters)";
}
