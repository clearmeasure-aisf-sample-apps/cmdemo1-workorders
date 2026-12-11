using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

public record WorkOrderSpecificationQuery : IRequest<WorkOrder[]>, IRemotableRequest
{
    public void MatchStatus(WorkOrderStatus? status)
    {
        StatusKey = status?.Key;
    }

    public void MatchAssignee(Employee? assignee)
    {
        Assignee = assignee;
    }

    public void MatchCreator(Employee? creator)
    {
        Creator = creator;
    }

    public void MatchOverdueOnly(bool overdueOnly)
    {
        OverdueOnly = overdueOnly;
    }

    /// <summary>Restricts the result to open work orders due from today through the next six days.</summary>
    public void MatchDueThisWeekOnly(bool dueThisWeekOnly)
    {
        DueThisWeekOnly = dueThisWeekOnly;
    }

    /// <summary>Restricts the result to In Progress work orders that are waiting on a vendor.</summary>
    public void MatchWaitingOnVendorOnly(bool waitingOnVendorOnly)
    {
        WaitingOnVendorOnly = waitingOnVendorOnly;
    }

    /// <summary>Restricts the result to work orders with no assignee.</summary>
    public void MatchUnassignedOnly(bool unassignedOnly)
    {
        UnassignedOnly = unassignedOnly;
    }

    /// <summary>Restricts the result to one priority; null matches every priority.</summary>
    public void MatchPriority(WorkOrderPriority? priority)
    {
        Priority = priority;
    }

    /// <summary>Restricts the result to one building; null or blank matches every building.</summary>
    public void MatchBuilding(string? building)
    {
        Building = building;
    }

    /// <summary>Restricts the result to one room; null or blank matches every room.</summary>
    public void MatchRoom(string? room)
    {
        Room = room;
    }

    /// <summary>Restricts the result to work orders with no building (null or empty).</summary>
    public void MatchNoBuilding(bool noBuilding)
    {
        NoBuilding = noBuilding;
    }

    /// <summary>Restricts the result to work orders with no room (null or empty).</summary>
    public void MatchNoRoom(bool noRoom)
    {
        NoRoom = noRoom;
    }

    /// <summary>Restricts the result to open work orders (Draft, Assigned, In Progress).</summary>
    public void MatchOpenOnly(bool openOnly)
    {
        OpenOnly = openOnly;
    }

    /// <summary>Restricts the result to work orders completed within the last <paramref name="days"/> days.</summary>
    public void MatchCompletedWithinDays(int? days)
    {
        CompletedWithinDays = days;
    }

    /// <summary>
    /// Restricts the result to work orders whose number, title, room, creator or assignee name contains
    /// the text, ignoring case.
    /// </summary>
    public void MatchSearchText(string? searchText)
    {
        SearchText = searchText;
    }

    /// <summary>
    /// When <paramref name="orderByDueDate"/> is true, results are ordered by due date with
    /// work orders that have no due date last. Otherwise the handler keeps newest-first order.
    /// </summary>
    public void MatchDueDateOrder(bool orderByDueDate, bool descending = false)
    {
        OrderByDueDate = orderByDueDate;
        DueDateDescending = orderByDueDate && descending;
    }

    public string? StatusKey { get; set; }

    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public Employee? Assignee { get; set; }

    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public Employee? Creator { get; set; }

    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public bool OverdueOnly { get; set; }

    /// <summary>When true only open work orders due from today through the next six days match.</summary>
    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public bool DueThisWeekOnly { get; set; }

    /// <summary>When true only In Progress work orders waiting on a vendor match.</summary>
    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public bool WaitingOnVendorOnly { get; set; }

    /// <summary>When true only work orders with no assignee match.</summary>
    // ReSharper disable once MemberCanBePrivate.Global -- required for System.Text.Json round-trip serialization (remoting protocol)
    public bool UnassignedOnly { get; set; }

    /// <summary>Priority to match; null matches every priority.</summary>
    public WorkOrderPriority? Priority { get; set; }

    /// <summary>Building to match; null or blank matches every building.</summary>
    public string? Building { get; set; }

    /// <summary>Room to match; null or blank matches every room.</summary>
    public string? Room { get; set; }

    /// <summary>When true matches work orders with no building (null or empty).</summary>
    public bool NoBuilding { get; set; }

    /// <summary>When true matches work orders with no room (null or empty).</summary>
    public bool NoRoom { get; set; }

    /// <summary>When true only Draft, Assigned and In Progress work orders match.</summary>
    public bool OpenOnly { get; set; }

    /// <summary>When set only work orders completed within this many days match.</summary>
    public int? CompletedWithinDays { get; set; }

    /// <summary>Free text matched against number, title, room, creator and assignee names.</summary>
    public string? SearchText { get; set; }

    /// <summary>When true, order by due date with work orders that have no due date last.</summary>
    public bool OrderByDueDate { get; set; }

    /// <summary>When <see cref="OrderByDueDate"/> is true, latest due date first. Undated work orders stay last.</summary>
    public bool DueDateDescending { get; set; }

    /// <summary>
    /// Most work orders to return, applied at the database after ordering; null returns every match. Set by
    /// list callers that must stay bounded, such as the MCP <c>list-work-orders</c> tool.
    /// </summary>
    public int? Take { get; set; }

    public WorkOrderStatus? Status => StatusKey != null ? WorkOrderStatus.FromKey(StatusKey) : null;
}
