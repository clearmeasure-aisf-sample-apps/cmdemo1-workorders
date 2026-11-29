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
        var state = new CsvScanState();
        for (var i = 0; i < record.Length; i++)
        {
            var advance = Step(record, i, state);
            i += advance - 1;
        }

        state.FinishField();
        return new CsvRecord([.. state.Fields], state.InQuotes);
    }

    /// <summary>
    /// Consumes one character of the scan at <paramref name="index"/>, updating <paramref name="state"/> in place.
    /// Returns how many characters were consumed.
    /// </summary>
    private static int Step(string record, int index, CsvScanState state)
    {
        var ch = record[index];
        if (ch == '"')
        {
            if (state.InQuotes && Next(record, index) == '"')
            {
                state.Field.Append('"');
                return 2;
            }

            state.InQuotes = !state.InQuotes;
            return 1;
        }

        if (!state.InQuotes && ch == ',')
        {
            state.FinishField();
            return 1;
        }

        state.Field.Append(ch);
        return 1;
    }

    /// <summary>Returns the character after <paramref name="index"/>, or <see cref="char.MinValue"/> at end of record.</summary>
    private static char Next(string record, int index) =>
        index + 1 < record.Length ? record[index + 1] : char.MinValue;

    /// <summary>
    /// The mutable state of one CSV quote scan: the field being built, the completed fields and the current
    /// quote-open flag. A comma moves the field under construction into the completed fields.
    /// </summary>
    private sealed class CsvScanState
    {
        public StringBuilder Field { get; } = new();
        public List<string> Fields { get; } = [];
        public bool InQuotes { get; set; }

        public void FinishField()
        {
            Fields.Add(Field.ToString());
            Field.Clear();
        }
    }
}
