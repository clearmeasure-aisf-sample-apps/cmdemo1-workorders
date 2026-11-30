namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// The MCP work-order tool messages for required fields that have no per-field rule value object.
/// </summary>
public static class WorkOrderFieldMessages
{
    /// <summary>MCP create-work-order message when description is blank.</summary>
    public const string DescriptionRequired = "Description is required.";

    /// <summary>MCP save-work-order message when a title patch is blank.</summary>
    public const string TitleFieldRequired = "The Title field is required.";

    /// <summary>MCP edit tools message when the work-order number is blank.</summary>
    public const string WorkOrderNumberRequired = "Work order number is required.";
}
