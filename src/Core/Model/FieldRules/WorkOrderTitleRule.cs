namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Value object for work-order title length rules.
/// <see cref="MaxLength"/> and the message constants can be referenced from DataAnnotations attributes.
/// </summary>
public readonly record struct WorkOrderTitleRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Title"/>.</summary>
    public const int MaxLength = WorkOrder.TitleMaxLength;

    /// <summary>User-visible message when the title is too long.</summary>
    public const string Message = "Title cannot exceed 600 characters.";

    /// <summary>Title length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? title) =>
        Exceeds(title, MaxLength) ? Message : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
