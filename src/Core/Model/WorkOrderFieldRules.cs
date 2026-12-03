using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// The MCP tool-description and parameter-description strings for work-order fields. Required-field
/// messages live in <see cref="FieldRules.WorkOrderFieldMessages"/>; the building CSV wording lives on
/// <see cref="FieldRules.WorkOrderBuildingRule"/>; all other limit and over-length messages are read by
/// validators, the manage form, MCP tools and CSV import from the per-field rule value objects, so a
/// limit change stays in Core; characterization tests fail when a limit changes without updating the
/// matching message.
/// </summary>
public static class WorkOrderFieldRules
{


    /// <summary>
    /// MCP create-work-order tool description, built by <see cref="WorkOrderToolDescriptionBuilder.CreateWorkOrderTool"/>.
    /// The embedded building limit is pinned to <see cref="WorkOrderBuildingRule.MaxLength"/>
    /// by <c>WorkOrderFieldRulesLimitEmbeddingTests</c>.
    /// </summary>
    public static readonly string CreateWorkOrderToolDescription = WorkOrderToolDescriptionBuilder.CreateWorkOrderTool();

    /// <summary>MCP building parameter description, built by <see cref="WorkOrderToolDescriptionBuilder.BuildingParameter"/> (limit pinned by LimitEmbedding tests).</summary>
    public static readonly string BuildingParameterDescription = WorkOrderToolDescriptionBuilder.BuildingParameter();

    /// <summary>MCP building parameter description when empty clears the field, built by <see cref="WorkOrderToolDescriptionBuilder.BuildingParameterClear"/>.</summary>
    public static readonly string BuildingParameterClearDescription = WorkOrderToolDescriptionBuilder.BuildingParameterClear();

    /// <summary>MCP update-work-order tool description, built by <see cref="WorkOrderToolDescriptionBuilder.UpdateWorkOrderTool"/> (limit pinned by LimitEmbedding tests).</summary>
    public static readonly string UpdateWorkOrderToolDescription = WorkOrderToolDescriptionBuilder.UpdateWorkOrderTool();

    /// <summary>MCP execute-work-order-command tool description, built by <see cref="WorkOrderToolDescriptionBuilder.ExecuteWorkOrderCommandTool"/> (limit pinned by LimitEmbedding tests).</summary>
    public static readonly string ExecuteWorkOrderCommandToolDescription = WorkOrderToolDescriptionBuilder.ExecuteWorkOrderCommandTool();

    /// <summary>MCP shelve reason parameter description, built by <see cref="WorkOrderToolDescriptionBuilder.ShelveReasonParameter"/> (limit pinned by LimitEmbedding tests).</summary>
    public static readonly string ShelveReasonParameterDescription = WorkOrderToolDescriptionBuilder.ShelveReasonParameter();
}
