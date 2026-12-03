namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order instructions length rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderInstructionsRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Instructions"/>.</summary>
    public const int MaxLength = WorkOrder.InstructionsMaxLength;

    /// <summary>User-visible message when the instructions are too long.</summary>
    public const string Message = "Instructions cannot exceed 4000 characters.";

    /// <summary>Instructions length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Error(string? instructions) =>
        WorkOrderLengths.Exceeds(instructions, MaxLength) ? Message : null;
}
