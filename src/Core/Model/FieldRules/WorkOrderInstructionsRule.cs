namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order instructions length rules.
/// <see cref="CannotExceed"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderInstructionsRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Instructions"/>.</summary>
    public const int MaxLength = WorkOrder.InstructionsMaxLength;

    /// <summary>User-visible message when the instructions are too long.</summary>
    public const string CannotExceed = "Instructions cannot exceed 4000 characters.";

    /// <summary>Instructions length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Error(string? instructions) =>
        Exceeds(instructions, MaxLength) ? CannotExceed : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
