namespace ClearMeasure.Bootcamp.Core.Model.Intake;

/// <summary>
/// A draft work order an intake parser read from a free-text facility request. Nothing is saved: a person reviews
/// the draft before it becomes a work order.
/// </summary>
public record WorkOrderIntakeDraft
{
    /// <summary>Short imperative title, e.g. "Repair Leaking Sink".</summary>
    public required string Title { get; init; }

    /// <summary>One sentence describing the problem and where it is.</summary>
    public required string Description { get; init; }

    /// <summary>The room number or named place, or <c>null</c> when none was given.</summary>
    public string? RoomNumber { get; init; }

    /// <summary>The checked due date (see <see cref="IntakeDueDate"/>).</summary>
    public IntakeDueDate DueDate { get; init; }

    /// <summary>The user name of the person the requester asked for, or <c>null</c>.</summary>
    public string? AssigneeUserName { get; init; }

    /// <summary>The suggested category, e.g. "Plumbing".</summary>
    public required string Category { get; init; }

    /// <summary>The title cut to <paramref name="maxLength"/> characters when it is longer.</summary>
    public string TitleWithin(int maxLength) => Title[..Math.Min(Title.Length, maxLength)];

    /// <summary>The draft's room or place when it has one, otherwise <paramref name="current"/>.</summary>
    public string? RoomOr(string? current) => RoomNumber ?? current;

    /// <summary>
    /// The entry of <paramref name="userNames"/> that is the assignee the requester asked for (case-insensitive), or
    /// <paramref name="current"/> when the draft names nobody or nobody in the list.
    /// </summary>
    public string? AssigneeIn(IEnumerable<string> userNames, string? current) =>
        userNames.FirstOrDefault(n => n.Length > 0 && string.Equals(n, AssigneeUserName, StringComparison.OrdinalIgnoreCase)) ?? current;
}
