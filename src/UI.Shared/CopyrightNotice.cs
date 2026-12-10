namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>Year shown in the copyright line of the site and print footers.</summary>
public static class CopyrightNotice
{
    private const int EarliestYear = 2027;

    /// <summary>The clock's UTC year, never earlier than 2027.</summary>
    public static int Year(TimeProvider clock) => Math.Max(clock.GetUtcNow().Year, EarliestYear);
}
