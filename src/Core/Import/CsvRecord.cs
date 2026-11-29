namespace ClearMeasure.Bootcamp.Core.Import;

/// <summary>
/// One CSV record scanned to its fields, plus the final quote state: whether the record ends inside a quoted
/// field (an odd number of unescaped quotes).
/// </summary>
public sealed record CsvRecord(string[] Fields, bool HasUnclosedQuote);
