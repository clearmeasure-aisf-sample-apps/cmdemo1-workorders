namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Value object for work-order instructions length rules.
/// <see cref="MaxLength"/> and the message constant can be referenced from DataAnnotations attributes.
/// </summary>
public readonly record struct WorkOrderInstructionsRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Instructions"/>.</summary>
    public const int MaxLength = WorkOrder.InstructionsMaxLength;

    /// <summary>User-visible message when the instructions are too long.</summary>
    public const string Message = "Instructions cannot exceed 4000 characters.";

    /// <summary>Instructions length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? instructions) =>
        Exceeds(instructions, MaxLength) ? Message : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
