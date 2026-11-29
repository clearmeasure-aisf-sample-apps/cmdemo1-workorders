namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Work-order building length rules.
/// <see cref="Message"/> can be referenced from DataAnnotations attributes; <see cref="ValidateCsv"/> supplies the distinct CSV import wording.
/// </summary>
public static class WorkOrderBuildingRule
{
    /// <summary>Maximum length of <see cref="WorkOrder.Building"/>.</summary>
    private const int MaxLength = WorkOrder.BuildingMaxLength;

    /// <summary>User-visible message when the building is too long.</summary>
    public const string Message = "Building cannot exceed 100 characters.";

    /// <summary>
    /// CSV import wording for an over-long building (kept distinct from <see cref="Message"/>).
    /// </summary>
    private const string CsvMessage = WorkOrderFieldRules.BuildingMustBeAtMost;

    /// <summary>Building length error for forms and MCP, or null when within the limit.</summary>
    public static string? Validate(string? building) =>
        Exceeds(building, MaxLength) ? Message : null;

    /// <summary>Building length error for CSV import (distinct wording).</summary>
    public static string? ValidateCsv(string? building) =>
        Exceeds(building, MaxLength) ? CsvMessage : null;

    /// <summary>True when <paramref name="value"/> is longer than <paramref name="maxLength"/>.</summary>
    private static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
