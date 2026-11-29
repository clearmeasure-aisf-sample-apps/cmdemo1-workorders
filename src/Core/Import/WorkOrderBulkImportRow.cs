using System.Globalization;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;

namespace ClearMeasure.Bootcamp.Core.Import;

/// <summary>
/// One logical row from a work-order bulk-import CSV after parsing (line numbers are 1-based file lines).
/// </summary>
public sealed record WorkOrderBulkImportRow(int LineNumber, string? Title, string? Description, string? CreatorUsername, string? RoomNumber,
    string? Building = null,
    WorkOrderPriority? Priority = null,
    DateOnly? DueDate = null,
    string? Error = null)
{
    /// <summary>
    /// Builds a row from a header and its CSV fields: reads the named columns, parses priority (case-insensitive)
    /// and due date (yyyy-MM-dd), and sets Error to the first failing check.
    /// </summary>
    public static WorkOrderBulkImportRow Create(CsvHeader header, IReadOnlyList<string> fields, int lineNumber)
    {
        var building = header.Cell(fields, WorkOrderBulkImportColumns.Building);
        var description = header.Cell(fields, WorkOrderBulkImportColumns.Description);
        var priorityText = header.Cell(fields, WorkOrderBulkImportColumns.Priority);
        var dueDateText = header.Cell(fields, WorkOrderBulkImportColumns.DueDate);
        var priority = ParsePriority(priorityText);
        var dueDate = ParseDueDate(dueDateText);

        return new WorkOrderBulkImportRow(
            lineNumber,
            header.Cell(fields, WorkOrderBulkImportColumns.Title),
            description,
            header.Cell(fields, WorkOrderBulkImportColumns.CreatorUsername),
            header.Cell(fields, WorkOrderBulkImportColumns.RoomNumber),
            building,
            priority,
            dueDate,
            BuildingError(building) ?? DescriptionError(description) ?? PriorityError(priorityText, priority) ?? DueDateError(dueDateText, dueDate));
    }

    private static WorkOrderPriority? ParsePriority(string? text) =>
        text != null && char.IsLetter(text[0])
            && Enum.TryParse<WorkOrderPriority>(text, ignoreCase: true, out var value) && Enum.IsDefined(value)
            ? value
            : null;

    private static DateOnly? ParseDueDate(string? text) =>
        text != null && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
            out var value)
            ? value
            : null;

    private static string? PriorityError(string? text, WorkOrderPriority? parsed) =>
        text != null && parsed == null
            ? $"Priority '{text}' is not valid. Expected one of: {string.Join(", ", Enum.GetNames<WorkOrderPriority>())}."
            : null;

    private static string? DueDateError(string? text, DateOnly? parsed) =>
        text != null && parsed == null ? $"DueDate '{text}' is not a valid date (expected yyyy-MM-dd)." : null;

    private static string? BuildingError(string? building) =>
        WorkOrderBuildingRule.ValidateCsv(building);

    private static string? DescriptionError(string? description) =>
        WorkOrderDescriptionRule.Validate(description);
}
