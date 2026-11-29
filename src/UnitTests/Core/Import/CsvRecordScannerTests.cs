using ClearMeasure.Bootcamp.Core.Import;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Import;

/// <summary>
/// Tests for the shared record scanner: splitting one record into its fields (the same cases as
/// <see cref="CsvFieldsTests"/>) and the final quote-open state (odd/even quote parity where doubled quotes are skipped).
/// </summary>
[TestFixture]
public class CsvRecordScannerTests
{
    private static IEnumerable<TestCaseData> Records() =>
    [
        new("a,b,c", new[] { "a", "b", "c" }),
        new("a,,c,", new[] { "a", "", "c", "" }),
        new("\"x, y\",z", new[] { "x, y", "z" }),
        new("\"say \"\"hi\"\"\",z", new[] { "say \"hi\"", "z" }),
        new("\"two\nlines\",z", new[] { "two\nlines", "z" }),
        new("ab\"c,d", new[] { "abc,d" }),
        new("a\"b,c\"d", new[] { "ab,cd" }),
        new("", new[] { "" }),
        new(",", new[] { "", "" }),
        new("\"\"", new[] { "" }),
        new("\"\",x", new[] { "", "x" }),
        new("\"unclosed", new[] { "unclosed" })
    ];

    [TestCaseSource(nameof(Records))]
    public void Scan_PlainQuotedAndMultilineRecords_ReturnsExpectedFields(string record, string[] expectedFields)
    {
        var result = CsvRecordScanner.Scan(record);

        result.Fields.ShouldBe(expectedFields);
    }

    private static IEnumerable<TestCaseData> RawRecords() => Records().Select(record => new TestCaseData(record.Arguments[0]));

    [TestCaseSource(nameof(RawRecords))]
    public void Scan_Records_ReturnsFieldsEqualToCsvFieldsSplit(string record)
    {
        var result = CsvRecordScanner.Scan(record);

        result.Fields.ShouldBe(CsvFields.Split(record).ToArray());
    }

    [TestCase("\"\"", false)]
    [TestCase("\"a", true)]
    [TestCase("a\"", true)]
    [TestCase("\"", true)]
    [TestCase("ab\"c,d", true)]
    [TestCase("a\"b,c\"d", false)]
    [TestCase("\"say \"\"hi\"\"\",z", false)]
    [TestCase("\"two\nlines\",z", false)]
    [TestCase("\"unclosed", true)]
    [TestCase("a,b,c", false)]
    [TestCase("", false)]
    public void Scan_RecordsWithQuotes_ReturnsFinalQuoteOpenStateByParity(string record, bool expectedHasUnclosedQuote)
    {
        var result = CsvRecordScanner.Scan(record);

        result.HasUnclosedQuote.ShouldBe(expectedHasUnclosedQuote);
    }
}
