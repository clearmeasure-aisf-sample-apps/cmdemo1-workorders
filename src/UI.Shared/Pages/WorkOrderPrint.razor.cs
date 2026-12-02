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

    [Parameter] public string? Number { get; set; }

    [Inject] private ChurchCalendar Calendar { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        if (!await FeatureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderPrint))
        {
            _unavailable = true;
            _loaded = true;
            return;
        }

        _workOrder = string.IsNullOrWhiteSpace(Number) ? null : await FindAsync(Number);
        _attachments = _workOrder == null
            ? []
            : await Bus.Send(new WorkOrderAttachmentsQuery(_workOrder.Id));
        _loaded = true;
    }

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
