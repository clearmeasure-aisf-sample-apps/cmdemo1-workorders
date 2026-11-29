using System.Text;

namespace ClearMeasure.Bootcamp.Core.Import;

/// <summary>
/// The shared CSV quote-scan state machine. One scan of a record yields both its split fields and the final
/// quote state: a quote toggles a quoted section, a doubled quote inside one is a literal quote, commas end a
/// field only outside a quoted section, and an unclosed quote at the end of the input stays leniently open.
/// </summary>
public static class CsvRecordScanner
{
    /// <summary>Scans <paramref name="record"/> in one pass into its fields and final quote-open state.</summary>
    public static CsvRecord Scan(string record)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < record.Length; i++)
        {
            if (inQuotes && record[i] == '"' && i + 1 < record.Length && record[i + 1] == '"')
            {
                field.Append('"');
                i++;
            }
            else if (record[i] == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (!inQuotes && record[i] == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(record[i]);
            }
        }

        fields.Add(field.ToString());
        return new CsvRecord([.. fields], inQuotes);
    }
}
