namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order comment rules: the single source of truth for message text shared by the
/// manage-page add box, the FluentValidation validator, and the state command guard.
/// </summary>
public static class WorkOrderCommentRule
{
    /// <summary>Maximum length of a comment body.</summary>
    public const int MaxLength = 2000;

    /// <summary>Message when a comment is empty or whitespace-only.</summary>
    public const string RequiredMessage = "A comment is required.";

    /// <summary>Message when a comment is longer than <see cref="MaxLength"/> characters.</summary>
    public const string Message = "Comment cannot exceed 2000 characters.";

    /// <summary>
    /// Required and length checks for a work-order comment.
    /// Passes a non-trimmed value; whitespace-only values are refused with <see cref="RequiredMessage"/>.
    /// </summary>
    public static string? Validate(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? RequiredMessage
            : WorkOrderLengths.Exceeds(text, MaxLength)
                ? Message
                : null;

    /// <summary>Trims surrounding whitespace; never returns null.</summary>
    public static string Normalize(string? text) => text?.Trim() ?? string.Empty;
}
