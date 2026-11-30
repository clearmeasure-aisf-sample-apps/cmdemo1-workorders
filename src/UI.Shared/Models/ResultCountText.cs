using System.Globalization;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// The result-count text shown in the Work Order Search header: the "N of M" count pill and the
/// "Showing a–b of M work orders" range line, including the empty state.
/// </summary>
public sealed record ResultCountText(int Count, int Total)
{
    /// <summary>"N of M": the results on display of the filtered total.</summary>
    public string CountText => string.Create(CultureInfo.InvariantCulture, $"{Count} of {Total}");

    /// <summary>
    /// "Showing a–b of M work orders" for the range <paramref name="first"/>..<paramref name="last"/>,
    /// and "Showing 0 of 0 work orders" when the total is zero (an empty result drops the dash range).
    /// </summary>
    public string RangeText(int first, int last) => Total == 0
        ? "Showing 0 of 0 work orders"
        : string.Create(CultureInfo.InvariantCulture, $"Showing {first}–{last} of {Pluralizer.Count(Total, "work order")}");

    /// <summary>The text for a view that shows every result (board view): "M of M".</summary>
    public static ResultCountText All(int total) => new(total, total);
}
