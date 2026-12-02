using System.Globalization;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

public partial class WorkOrderPrint : AppComponentBase
{
    private WorkOrder? _workOrder;
    private WorkOrderAttachment[] _attachments = [];
    private bool _loaded;
    private bool _unavailable;
    private bool _attachmentsEnabled;

    [Parameter] public string? Number { get; set; }

    [Inject] private ChurchCalendar Calendar { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        if (!await FeatureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderPrint))
        {
            MarkUnavailable();
            return;
        }

        await LoadOrderAndAttachmentsAsync();
    }

    private void MarkUnavailable()
    {
        _unavailable = true;
        _loaded = true;
    }

    private async Task LoadOrderAndAttachmentsAsync()
    {
        _attachmentsEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderAttachments);
        _workOrder = await FindOrderIfNumberPresentAsync();
        _attachments = await LoadAttachmentsIfOrderFoundAsync(_workOrder);
        _loaded = true;
    }

    private Task<WorkOrder?> FindOrderIfNumberPresentAsync() =>
        string.IsNullOrWhiteSpace(Number) ? Task.FromResult<WorkOrder?>(null) : FindAsync(Number);

    private Task<WorkOrderAttachment[]> LoadAttachmentsIfOrderFoundAsync(WorkOrder? workOrder) =>
        ShouldLoadAttachments(workOrder)
            ? Bus.Send(new WorkOrderAttachmentsQuery(workOrder!.Id))
            : Task.FromResult<WorkOrderAttachment[]>([]);

    private bool ShouldLoadAttachments(WorkOrder? workOrder) => _attachmentsEnabled && workOrder != null;

    private RenderFragment RenderPrintAttachments() =>
        _attachments.Length == 0 ? BuildNoAttachmentsFragment() : BuildAttachmentsListFragment();

    private static RenderFragment BuildNoAttachmentsFragment() => builder =>
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "data-testid", nameof(Elements.AttachmentsNone));
        builder.AddContent(2, "None");
        builder.CloseElement();
    };

    private RenderFragment BuildAttachmentsListFragment() => builder =>
    {
        builder.OpenElement(0, "ul");
        builder.AddAttribute(1, "data-testid", nameof(Elements.Attachments));
        builder.AddAttribute(2, "aria-labelledby", "print-attachments-heading");
        foreach (var attachment in _attachments)
        {
            builder.OpenElement(3, "li");
            builder.AddAttribute(4, "data-testid", nameof(Elements.AttachmentFileName));
            builder.AddContent(5, attachment.FileName);
            builder.CloseElement();
        }

        builder.CloseElement();
    };

    /// <summary>
    /// The browser's remoting bus throws when the server answers an unknown number with no work order,
    /// so a failed lookup is shown as "not found" rather than an unhandled error.
    /// </summary>
    private async Task<WorkOrder?> FindAsync(string number)
    {
        try
        {
            return await Bus.Send(new WorkOrderByNumberQuery(number));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private async Task PrintAsync() => await Js.InvokeVoidAsync("window.print");

    private static string Or(string? value) => string.IsNullOrWhiteSpace(value) ? "None" : value;

    private static string ChurchTime(DateTime? utc)
    {
        if (utc is null) return "None";
        var value = DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(value, ChurchTimeZone.Chicago).ToString("yyyy-MM-dd h:mm tt", CultureInfo.InvariantCulture);
    }

    private string DueDateText
    {
        get
        {
            if (_workOrder?.DueDate is null) return "None";
            var text = _workOrder.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var urgency = DueDateUrgencyPresenter.ScreenReaderText(
                DueDateUrgencyCalculator.Calculate(_workOrder, Calendar));
            return string.IsNullOrEmpty(urgency) ? text : $"{text} ({urgency})";
        }
    }

    public enum Elements
    {
        NotFound,
        PrintButton,
        Number,
        Title,
        Status,
        Priority,
        Building,
        Floor,
        RoomNumber,
        DueDate,
        Creator,
        Assignee,
        CreatedDate,
        AssignedDate,
        CompletedDate,
        Description,
        Instructions,
        Attachments,
        AttachmentsNone,
        AttachmentFileName
    }
}
