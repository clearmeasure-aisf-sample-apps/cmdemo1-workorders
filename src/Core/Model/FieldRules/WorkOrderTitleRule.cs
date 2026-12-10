namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order title length rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderTitleRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Title"/>.</summary>
    public const int MaxLength = WorkOrder.TitleMaxLength;

    /// <summary>Minimum length of a saved <see cref="WorkOrder.Title"/> after trimming.</summary>
    public const int MinimumTitleLength = 5;

    /// <summary>User-visible message when the title is too short.</summary>
    public const string MinimumMessage = "Title must be at least 5 characters.";

    /// <summary>User-visible message when the title is too long.</summary>
    public const string Message = "Title cannot exceed 600 characters.";

    /// <summary>Title length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Validate(string? title) =>
        WorkOrderLengths.Exceeds(title, MaxLength) ? Message : null;
}
