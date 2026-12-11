// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): NHibernate proxy / System.Text.Json set-by-convention requires mutable setters

using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.Core.Model;

public class WorkOrder : EntityBase<WorkOrder>
{
    /// <summary>
    /// Maximum length of <see cref="RoomNumber"/> entry in the form and validator.
    /// </summary>
    public const int RoomNumberEntryMaxLength = 50;

    /// <summary>
    /// Maximum length of <see cref="RoomNumber"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int RoomNumberMaxLength = 900;

    /// <summary>
    /// Maximum length of <see cref="Description"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int DescriptionMaxLength = 4000;

    /// <summary>
    /// Maximum length of <see cref="Instructions"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int InstructionsMaxLength = 4000;

    /// <summary>
    /// Maximum length of <see cref="Building"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int BuildingMaxLength = 100;

    /// <summary>
    /// Maximum length of <see cref="Floor"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int FloorMaxLength = 20;

    /// <summary>
    /// Maximum length of an optional external reference.
    /// </summary>
    public const int ExternalReferenceMaxLength = 100;

    /// <summary>
    /// Maximum length of optional notes on how to reach the room. The limit is 500 characters.
    /// </summary>
    public const int AccessNotesMaxLength = 500;

    /// <summary>
    /// Maximum length of <see cref="Title"/> accepted by persistence and the work-order form.
    /// </summary>
    public const int TitleMaxLength = 600;

    /// <summary>
    /// Title of the work order. Leading and trailing whitespace is removed when the value is set,
    /// which is the value stored on save. Whitespace between words is kept. A null value stays null.
    /// </summary>
    public string? Title
    {
        get;
        set => field = value?.Trim();
    } = "";

    public string? Description { get; set; } = "";

    public string? Instructions
    {
        get;
        set => field = GetTruncatedString(value);
    } = "";

    public string? RoomNumber { get; set; }

    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Draft;

    public Employee? Creator { get; set; }

    public Employee? Assignee { get; set; }

    public string? Number { get; set; }

    public string FriendlyStatus => Status.ToString();


    public DateTime? AssignedDate { get; set; }

    public DateTime? CreatedDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    /// <summary>
    /// Optional calendar due date (date-only, no time). Null when unset.
    /// </summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>
    /// How urgently the work order should be handled. Defaults to <see cref="WorkOrderPriority.Medium"/>.
    /// </summary>
    public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;

    /// <summary>
    /// Optional name of the building the work happens in (for example "Sanctuary"). Null when unset.
    /// </summary>
    public string? Building { get; set; }

    /// <summary>
    /// Optional floor the work happens on. Null when unset.
    /// </summary>
    public string? Floor { get; set; }

    /// <summary>
    /// Optional reference to an external system.
    /// </summary>
    public string? ExternalReference { get; set; }

    /// <summary>
    /// Optional notes on how to reach the room. Null when unset.
    /// </summary>
    public string? AccessNotes { get; set; }

    /// <summary>
    /// When the assignee started waiting on a vendor (parts, contractor, quote). Set while the assignee
    /// waits on a vendor; only meaningful while <see cref="Status"/> is In Progress. Null when not waiting.
    /// </summary>
    public DateTime? WaitingOnVendorSince { get; set; }

    /// <summary>
    /// Optional link to the vendor the assignee is waiting on while
    /// <see cref="WaitingOnVendorSince"/> is set. Null when no vendor is recorded. Cleared when the
    /// work order leaves the Waiting on Vendor state.
    /// </summary>
    public Guid? VendorId { get; set; }

    /// <summary>
    /// The vendor recorded in <see cref="VendorId"/>. Loaded with the work order; null when unset.
    /// </summary>
    public Vendor? Vendor { get; set; }

    /// <summary>
    /// <c>true</c> when the work order is In Progress and waiting on a vendor. A stale
    /// <see cref="WaitingOnVendorSince"/> on any other status is ignored.
    /// </summary>
    public bool IsWaitingOnVendor => Status == WorkOrderStatus.InProgress && WaitingOnVendorSince != null;

    /// <summary>
    /// Sets title and description from an AI reformat, truncating the description to
    /// <see cref="DescriptionMaxLength"/>.
    /// </summary>
    public void ApplyReformat(string? title, string? description)
    {
        Title = title ?? string.Empty;
        Description = TruncateDescription(description ?? string.Empty);
    }

    /// <summary>
    /// Truncates <paramref name="description"/> to <see cref="DescriptionMaxLength"/>.
    /// </summary>
    public static string TruncateDescription(string? description)
    {
        if (description == null)
        {
            return string.Empty;
        }
        return description.Length <= DescriptionMaxLength
            ? description
            : description[..DescriptionMaxLength];
    }

    private string GetTruncatedString(string? value)
    {
        if (value == null)
        {
            return string.Empty;
        }

        var maxLength = Math.Min(InstructionsMaxLength, value.Length);
        return value.Substring(0, maxLength);
    }

    public override Guid Id { get; set; }

    public override string ToString()
    {
        return "Work Order " + Number;
    }

    /// <summary>
    /// The single status-transition path: sets <see cref="Status"/> to <paramref name="status"/> and clears
    /// <see cref="WaitingOnVendorSince"/> and <see cref="VendorId"/> when the new status is not In Progress.
    /// </summary>
    public void ChangeStatus(WorkOrderStatus status)
    {
        Status = status;
        if (status != WorkOrderStatus.InProgress)
        {
            WaitingOnVendorSince = null;
            VendorId = null;
        }
    }

    public string GetMessage()
    {
        return $"Work Order {Number} is now in Status {Status}";
    }

    public bool CanReassign()
    {
        return Status == WorkOrderStatus.Draft;
    }

    /// <summary>
    /// Message shown when a newly chosen due date is earlier than today.
    /// </summary>
    public const string DueDateInThePastMessage = "The due date cannot be in the past.";

    /// <summary>
    /// A due date earlier than <paramref name="today"/> is refused when it differs from
    /// <paramref name="previousDueDate"/>. A null date and an unchanged date stay allowed.
    /// </summary>
    public static bool IsNewlySetPastDueDate(DateOnly? dueDate, DateOnly? previousDueDate, DateOnly today) =>
        dueDate is not null && dueDate != previousDueDate && dueDate.Value < today;

    /// <summary>
    /// Returns the urgency classification for this work order's due date relative to today
    /// in America/Chicago.
    /// </summary>
    public DueDateUrgency GetDueDateUrgency(TimeProvider timeProvider) =>
        DueDateUrgencyCalculator.Calculate(this, timeProvider);

    /// <summary>
    /// Returns <c>true</c> when the status is Draft, Assigned or In Progress
    /// (<see cref="WorkOrderSpecifications.Open"/>).
    /// </summary>
    public bool IsOpen() => WorkOrderSpecifications.IsOpen(this);

    /// <summary>
    /// Returns <c>true</c> when this work order's due date has passed and the work order
    /// is still open.
    /// </summary>
    public bool IsOverdue(TimeProvider timeProvider) =>
        GetDueDateUrgency(timeProvider) == DueDateUrgency.Overdue;

    public ICollection<WorkOrderAttachment> Attachments { get; set; } = new List<WorkOrderAttachment>();
}
