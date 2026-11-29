using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.McpServer.Tools.Arguments;

/// <summary>
/// Why an in-progress work order goes back to assigned. Shelve and InProgressToAssignedCommand require a reason;
/// length and required checks come from <see cref="WorkOrderReasonRule"/>.
/// </summary>
internal readonly record struct ShelveReason(string? Text, string? Error)
{
    public static ShelveReason For(string commandName, string? reason)
    {
        if (commandName is not ("Shelve" or "InProgressToAssignedCommand"))
        {
            return new ShelveReason(null, null);
        }

        var trimmed = reason?.Trim() ?? "";
        var error = trimmed.Length == 0
            ? WorkOrderReasonRule.McpRequiredMessage
            : WorkOrderReasonRule.Validate(trimmed);
        return error is { }
            ? new ShelveReason(null, error)
            : new ShelveReason(trimmed, null);
    }
}
