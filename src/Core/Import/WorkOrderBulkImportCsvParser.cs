using System.Text;

namespace ClearMeasure.Bootcamp.Core.Import;

/// <summary>
/// Parses CSV text with an optional header row. Supports quoted fields and comma separators.
/// </summary>
public static class WorkOrderBulkImportCsvParser
{
    /// <summary>
    /// Parses the stream as UTF-8 (BOM allowed) with the default <see cref="CsvImportRowLimitGuard"/>.
    /// Returns rows or an error message.
    /// </summary>
    public static WorkOrderBulkImportParseResult Parse(Stream stream, CancellationToken cancellationToken = default) =>
        Parse(stream, CsvImportRowLimitGuard.Default, cancellationToken);

    /// <summary>
    /// Parses the stream as UTF-8 (BOM allowed). Returns rows, or an error message when the CSV is invalid or has
    /// more data rows than <paramref name="rowLimit"/> allows (reading stops at the first row past the limit).
    /// </summary>
    public static WorkOrderBulkImportParseResult Parse(
        Stream stream,
        CsvImportRowLimitGuard rowLimit,
        CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096, leaveOpen: true);
        var records = new CsvLogicalLineReader(reader);
        if (records.ReadRecord(cancellationToken) is not { } headerRecord)
        {
            return WorkOrderBulkImportParseResult.Fail("CSV is empty.");
        }

        var header = CsvHeader.Parse(headerRecord);
        if (header.FirstMissing(WorkOrderBulkImportColumns.Required) is { } missingColumn)
        {
            return WorkOrderBulkImportParseResult.Fail(
                $"Missing required column \"{missingColumn}\". Expected header: {WorkOrderBulkImportColumns.ExpectedHeader}.");
        }

        return ParseRows(records, header, rowLimit, cancellationToken);
    }

    private static WorkOrderBulkImportParseResult ParseRows(
        CsvLogicalLineReader records,
        CsvHeader header,
        CsvImportRowLimitGuard rowLimit,
        CancellationToken cancellationToken)
    {
        var rows = new List<WorkOrderBulkImportRow>();
        while (records.ReadRecord(cancellationToken) is { } record)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(record))
            {
                continue;
            }

            if (!rowLimit.Allows(rows.Count + 1))
            {
                return WorkOrderBulkImportParseResult.Fail(rowLimit.OverLimitMessage);
            }

            rows.Add(WorkOrderBulkImportRow.Create(header, CsvFields.Split(record), records.LineNumber));
        }

        return WorkOrderBulkImportParseResult.Ok(rows);
    }
}
