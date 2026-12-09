namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Descriptor for one clickable KPI card on the dashboard.</summary>
public sealed record KpiCardSpec(string Label, int Count, string TestId, string Route)
{
    /// <summary>Optional automation ID attached to the numeric count element.</summary>
    public string? ValueTestId { get; init; }
}
