using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UI.Shared.Components;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>One row of the "Created by Me" work-order list.</summary>
public sealed class MyWorkOrderRowModel(WorkOrder order, DateTime utcNow)
{
    /// <summary>Assigned/In Progress orders older than this many days get the overdue nudge.</summary>
    private const int OverdueThresholdDays = 7;

    private static readonly WorkOrderStatus[] OverdueStatuses = [WorkOrderStatus.Assigned, WorkOrderStatus.InProgress];

    private static readonly Dictionary<WorkOrderStatus, string> BadgeCssClasses = new()
    {
        [WorkOrderStatus.Assigned] = "status-badge--assigned",
        [WorkOrderStatus.InProgress] = "status-badge--in-progress",
        [WorkOrderStatus.Complete] = "status-badge--complete",
        [WorkOrderStatus.Cancelled] = "status-badge--cancelled"
    };

    /// <summary>Work-order number.</summary>
    public string? Number => order.Number;

    /// <summary>Work-order title.</summary>
    public string? Title => order.Title;

    /// <summary>Friendly status name.</summary>
    public string Status => order.FriendlyStatus;

    /// <summary>Value of the row's data-testid attribute.</summary>
    public string TestId => $"{nameof(MyWorkOrders.Elements.MyWorkOrderRow)}-{order.Number}";

    /// <summary>Link to the manage page, or to search when the order has no number.</summary>
    public string Href => order.Number is null
        ? "workorder/search"
        : $"/workorder/manage/{order.Number}?mode=Edit";

    /// <summary>Number and title, or the number alone when the title is blank.</summary>
    public string Tooltip => string.IsNullOrWhiteSpace(order.Title) ? NumberOrPlaceholder : NumberAndTitle;

    /// <summary>Status badge modifier class.</summary>
    public string BadgeCssClass => BadgeCssClasses.GetValueOrDefault(order.Status, "status-badge--draft");

    /// <summary>Row classes, including the overdue modifier.</summary>
    public string CssClass => IsOverdue ? "my-work-order-row my-work-order-row--overdue" : "my-work-order-row";

    /// <summary>Days-open text; empty when the order has no dates.</summary>
    public string AgeText => DaysOpen is { } days ? FormatAge(days) : string.Empty;

    /// <summary>Overdue flag text; empty when the order is not overdue.</summary>
    public string FlagText => IsOverdue ? "overdue" : string.Empty;

    /// <summary>Explanation of the overdue flag.</summary>
    public string? FlagTitle => IsOverdue
        ? $"Sitting in {order.FriendlyStatus} for more than {OverdueThresholdDays} days"
        : null;

    /// <summary>True for an Assigned or In Progress order open beyond the threshold.</summary>
    public bool IsOverdue => OverdueStatuses.Contains(order.Status)
        && DaysOpen.GetValueOrDefault() > OverdueThresholdDays;

    /// <summary>Created date used for newest-first ordering.</summary>
    public DateTime SortDate => order.CreatedDate ?? DateTime.MinValue;

    private string NumberOrPlaceholder => order.Number ?? "Work order";

    private string NumberAndTitle => $"{order.Number} — {order.Title}";

    /// <summary>Open days measured from the assigned date when present, otherwise the created date.</summary>
    private int? DaysOpen => OpenSince is { } since ? DaysSince(since) : null;

    private DateTime? OpenSince => order.AssignedDate ?? order.CreatedDate;

    private int DaysSince(DateTime since) => Math.Max(0, (int)Math.Floor((utcNow - since).TotalDays));

    private static string FormatAge(int days) => days == 1 ? "1 day open" : $"{days} days open";
}
