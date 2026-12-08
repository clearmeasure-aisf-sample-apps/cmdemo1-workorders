using System.Globalization;

namespace ClearMeasure.Bootcamp.Core.Model.Intake;

/// <summary>
/// The due date an intake parser proposed, after the check the application makes before using it: the text must be a
/// <c>yyyy-MM-dd</c> date from today up to a year ahead. Anything else becomes no date, flagged for review, because the
/// small parsing model mostly errs in due-date arithmetic.
/// </summary>
/// <param name="Value">The checked date, or <c>null</c> when none was given or the proposal was rejected.</param>
/// <param name="NeedsReview"><c>true</c> when a date was proposed but rejected, so a person sets it.</param>
public readonly record struct IntakeDueDate(DateOnly? Value, bool NeedsReview)
{
    private const int HorizonDays = 366;

    /// <summary>The checked date when there is one, otherwise <paramref name="current"/>.</summary>
    public DateOnly? Or(DateOnly? current) => Value ?? current;

    /// <summary>Checks the due date text a parser returned against <paramref name="today"/> (church calendar).</summary>
    public static IntakeDueDate From(string? text, DateOnly today) =>
        string.IsNullOrWhiteSpace(text) ? new IntakeDueDate(null, false) : Checked(text.Trim(), today);

    private static IntakeDueDate Checked(string text, DateOnly today) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
        && IsWithinHorizon(date, today)
            ? new IntakeDueDate(date, false)
            : new IntakeDueDate(null, true);

    private static bool IsWithinHorizon(DateOnly date, DateOnly today) =>
        date >= today && date <= today.AddDays(HorizonDays);
}
