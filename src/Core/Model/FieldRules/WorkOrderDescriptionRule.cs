namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order description length rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderDescriptionRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Description"/>.</summary>
    private const int MaxLength = WorkOrder.DescriptionMaxLength;

    /// <summary>User-visible message when the description is too long.</summary>
    public const string Message = "Description cannot exceed 4000 characters.";

    /// <summary>Description length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? description) =>
        Exceeds(description, MaxLength) ? Message : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
