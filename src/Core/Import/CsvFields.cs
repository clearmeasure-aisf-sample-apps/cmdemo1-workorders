namespace ClearMeasure.Bootcamp.Core.Import;

/// <summary>
/// Splits one CSV record into its fields: comma separated; a field in double quotes may hold commas, line breaks and
/// doubled quotes (<c>""</c> is one quote). Splitting is the shared <see cref="CsvRecordScanner"/> quote-scan state
/// machine.
/// </summary>
public static class CsvFields
{
    /// <summary>Splits <paramref name="record"/> into its fields using the shared <see cref="CsvRecordScanner"/>.</summary>
    public static List<string> Split(string record) => [.. CsvRecordScanner.Scan(record).Fields];

}
