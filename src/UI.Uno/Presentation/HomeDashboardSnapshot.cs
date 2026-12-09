using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Snapshot rendered by the home dashboard.</summary>
public sealed record HomeDashboardSnapshot
{
    /// <summary>Signed-in username, or null when anonymous.</summary>
    public string? UserName { get; init; }

    /// <summary>True when the current user may create work orders.</summary>
    public bool CanCreate { get; init; }

    /// <summary>Summary card counts for the signed-in user.</summary>
    public WorkOrderSearchSummary? Summary { get; init; }

    /// <summary>Work order counts keyed by status.</summary>
    public Dictionary<string, int>? StatusCounts { get; init; }

    /// <summary>Most recently updated work orders.</summary>
    public WorkOrder[] Recent { get; init; } = [];
}
