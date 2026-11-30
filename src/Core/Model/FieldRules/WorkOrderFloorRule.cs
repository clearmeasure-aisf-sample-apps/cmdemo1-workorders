namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order floor length rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes.
/// </summary>
public static class WorkOrderFloorRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Floor"/>.</summary>
    public const int MaxLength = WorkOrder.FloorMaxLength;

    /// <summary>User-visible message when the floor is too long.</summary>
    public const string Message = "Floor cannot exceed 20 characters.";

    /// <summary>Floor length error, or null when within <see cref="MaxLength"/>.</summary>
    public static string? Error(string? floor) =>
        WorkOrderLengths.Exceeds(floor, MaxLength) ? Message : null;
}
