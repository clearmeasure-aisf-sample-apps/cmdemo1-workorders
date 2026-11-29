namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Value object for work-order description length rules.
/// <see cref="MaxLength"/> and the message constant can be referenced from DataAnnotations attributes.
/// </summary>
public readonly record struct WorkOrderDescriptionRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Description"/>.</summary>
    public const int MaxLength = WorkOrder.DescriptionMaxLength;

    /// <summary>User-visible message when the description is too long.</summary>
    public const string Message = "Description cannot exceed 4000 characters.";

    /// <summary>Description length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? description) =>
        Exceeds(description, MaxLength) ? Message : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
