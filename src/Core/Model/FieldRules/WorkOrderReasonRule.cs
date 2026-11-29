using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Value object for work-order shelve reason rules.
/// <see cref="MaxLength"/> and the message constants can be referenced from DataAnnotations attributes.
/// </summary>
public readonly record struct WorkOrderReasonRule
{
    /// <summary>Maximum length of a shelve reason.</summary>
    public const int MaxLength = InProgressToAssignedCommand.ReasonMaxLength;

    /// <summary>Manage-page message when shelving without a reason.</summary>
    public const string RequiredMessage = "A reason is required to shelve a work order.";

    /// <summary>MCP shelve-tool wording when a reason is missing (kept byte-identical to prior MCP text).</summary>
    public const string McpRequiredMessage = "Shelve requires a reason.";

    /// <summary>User-visible message when a shelve reason is too long.</summary>
    public const string Message = "Reason cannot exceed 200 characters.";

    /// <summary>
    /// Required and length checks for a manage-page shelve reason.
    /// Passes a non-trimmed value; whitespace-only values are refused with <see cref="RequiredMessage"/>.
    /// </summary>
    public static string? Validate(string? reason) =>
        string.IsNullOrWhiteSpace(reason)
            ? RequiredMessage
            : Exceeds(reason, MaxLength)
                ? Message
                : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
