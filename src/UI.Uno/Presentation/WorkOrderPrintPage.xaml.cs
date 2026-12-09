using System.Globalization;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Print-friendly work order detail view.</summary>
public sealed partial class WorkOrderPrintPage : UserControl
{
    private readonly IBus _bus;
    private readonly IFeatureFlags _flags;
    private readonly ChurchCalendar _calendar;
    private readonly AppRouter _router;
    private readonly string? _number;

    /// <summary>Creates the print page for the requested work order number.</summary>
    public WorkOrderPrintPage(IServiceProvider services, string? number)
    {
        InitializeComponent();
        _bus = services.GetRequiredService<IBus>();
        _flags = services.GetRequiredService<IFeatureFlags>();
        _calendar = services.GetRequiredService<ChurchCalendar>();
        _router = services.GetRequiredService<AppRouter>();
        _number = number;
        BrowserInterop.SetTitle($"Print Work Order {number} - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!await _flags.IsEnabledAsync(FeatureFlagNames.WorkOrderPrint))
        {
            StatusText.Text = "Print view is unavailable.";
            AutomationProperties.SetAutomationId(StatusText, "print-unavailable");
            return;
        }

        var order = await FindOrderAsync();
        if (order is null)
        {
            StatusText.Text = "Work order not found";
            AutomationProperties.SetAutomationId(StatusText, nameof(WorkOrderPrint.Elements.NotFound));
            BackLink.Visibility = Visibility.Visible;
            return;
        }

        StatusText.Visibility = Visibility.Collapsed;
        PrintContent.Visibility = Visibility.Visible;
        RenderDetails(order);
        await RenderAttachmentsAsync(order);
    }

    private async Task<WorkOrder?> FindOrderAsync()
    {
        if (string.IsNullOrWhiteSpace(_number)) return null;
        try
        {
            return await _bus.Send(new WorkOrderByNumberQuery(_number));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private void RenderDetails(WorkOrder order)
    {
        NumberText.Text = order.Number ?? "";
        DetailsPanel.Children.Clear();
        AddField("Title", Or(order.Title), nameof(WorkOrderPrint.Elements.Title));
        AddField("Status", order.FriendlyStatus, nameof(WorkOrderPrint.Elements.Status));
        AddField("Priority", order.Priority.ToString(), nameof(WorkOrderPrint.Elements.Priority));
        AddField("Building", Or(order.Building), nameof(WorkOrderPrint.Elements.Building));
        AddField("Floor", Or(order.Floor), nameof(WorkOrderPrint.Elements.Floor));
        AddField("Room", Or(order.RoomNumber), nameof(WorkOrderPrint.Elements.RoomNumber));
        AddField("Due date", FormatDueDate(order), nameof(WorkOrderPrint.Elements.DueDate));
        AddField("Creator", Or(order.Creator?.DisplayName), nameof(WorkOrderPrint.Elements.Creator));
        AddField("Assignee", Or(order.Assignee?.DisplayName), nameof(WorkOrderPrint.Elements.Assignee));
        AddField("Created", ChurchTime(order.CreatedDate), nameof(WorkOrderPrint.Elements.CreatedDate));
        AddField("Assigned", ChurchTime(order.AssignedDate), nameof(WorkOrderPrint.Elements.AssignedDate));
        AddField("Completed", ChurchTime(order.CompletedDate), nameof(WorkOrderPrint.Elements.CompletedDate));
        AddField("Description", Or(order.Description), nameof(WorkOrderPrint.Elements.Description));
        AddField("Instructions", Or(order.Instructions), nameof(WorkOrderPrint.Elements.Instructions));
    }

    private async Task RenderAttachmentsAsync(WorkOrder order)
    {
        if (!await _flags.IsEnabledAsync(FeatureFlagNames.WorkOrderAttachments)) return;
        AttachmentsPanel.Visibility = Visibility.Visible;
        AttachmentsPanel.Children.Clear();
        AttachmentsPanel.Children.Add(new TextBlock { Text = "Attachments", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });

        var attachments = await _bus.Send(new WorkOrderAttachmentsQuery(order.Id));
        if (attachments.Length == 0)
        {
            var none = new TextBlock { Text = "None" };
            AutomationProperties.SetAutomationId(none, nameof(WorkOrderPrint.Elements.AttachmentsNone));
            AttachmentsPanel.Children.Add(none);
            return;
        }

        var list = new StackPanel { Spacing = 4 };
        AutomationProperties.SetAutomationId(list, nameof(WorkOrderPrint.Elements.Attachments));
        foreach (var attachment in attachments)
        {
            var item = new TextBlock { Text = attachment.FileName };
            AutomationProperties.SetAutomationId(item, nameof(WorkOrderPrint.Elements.AttachmentFileName));
            list.Children.Add(item);
        }

        AttachmentsPanel.Children.Add(list);
    }

    private void AddField(string label, string value, string testId)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = label + ":", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, MinWidth = 110 });
        var val = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(val, testId);
        row.Children.Add(val);
        DetailsPanel.Children.Add(row);
    }

    private string FormatDueDate(WorkOrder order)
    {
        if (order.DueDate is null) return "None";
        var text = order.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var urgency = DueDateUrgencyPresenter.ScreenReaderText(DueDateUrgencyCalculator.Calculate(order, _calendar));
        return string.IsNullOrEmpty(urgency) ? text : $"{text} ({urgency})";
    }

    private static string Or(string? value) => string.IsNullOrWhiteSpace(value) ? "None" : value;

    private static string ChurchTime(DateTime? utc) => utc is null
        ? "None"
        : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), ChurchTimeZone.Chicago)
            .ToString("yyyy-MM-dd h:mm tt", CultureInfo.InvariantCulture);

    private void OnPrintClick(object sender, RoutedEventArgs e) => BrowserInterop.PrintPage();

    private void OnBackClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/workorder/search");
}
