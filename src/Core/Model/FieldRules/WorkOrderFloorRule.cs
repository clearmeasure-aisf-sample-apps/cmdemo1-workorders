namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order floor length rules.
/// <see cref="CannotExceed"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderFloorRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Floor"/>.</summary>
    public const int MaxLength = WorkOrder.FloorMaxLength;

    /// <summary>User-visible message when the floor is too long.</summary>
    public const string CannotExceed = "Floor cannot exceed 20 characters.";

    /// <summary>Floor length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Error(string? floor) =>
        Exceeds(floor, MaxLength) ? CannotExceed : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
