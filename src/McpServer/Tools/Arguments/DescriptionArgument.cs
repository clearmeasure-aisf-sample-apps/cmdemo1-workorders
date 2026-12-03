using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.McpServer.Tools.Arguments;

/// <summary>
/// A work-order description given to an MCP tool as free text. Blank is an error; otherwise validated by <see cref="WorkOrderDescriptionRule"/>.
/// </summary>
internal readonly record struct DescriptionArgument(string? Value, string? Error)
{
    /// <summary>
    /// Parses raw description text, returning a required-field error when blank or a rule error when invalid.
    /// </summary>
    public static DescriptionArgument Parse(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return new DescriptionArgument(null, WorkOrderFieldMessages.DescriptionRequired);
        }

        var error = WorkOrderDescriptionRule.Validate(description);
        return new DescriptionArgument(error is null ? description : null, error);
    }
}
