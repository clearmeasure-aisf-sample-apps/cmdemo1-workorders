using System.Globalization;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Reports dashboard rendering summary bar charts and CSV export without external charting packages.</summary>
public sealed partial class ReportsPage : UserControl
{
    private readonly ReportsModel _model;
    private readonly IFeatureFlags _flags;
    private readonly TimeProvider _clock;
    private WorkOrderReportsData? _data;

    /// <summary>Creates the Reports page.</summary>
    public ReportsPage(IServiceProvider services)
    {
        InitializeComponent();
        _model = new ReportsModel(services.GetRequiredService<IBus>());
        _flags = services.GetRequiredService<IFeatureFlags>();
        _clock = services.GetRequiredService<TimeProvider>();
        BrowserInterop.SetTitle("Reports - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var csvEnabled = await _flags.IsEnabledAsync(FeatureFlagNames.CsvExport);
        if (!await _flags.IsEnabledAsync(FeatureFlagNames.Reports))
        {
            StatusText.Text = "Reports is unavailable.";
            AutomationProperties.SetAutomationId(StatusText, "reports-unavailable");
            return;
        }

        ExportButton.Visibility = csvEnabled ? Visibility.Visible : Visibility.Collapsed;
        _data = await _model.Report;
        if (_data is null) return;

        StatusText.Visibility = Visibility.Collapsed;
        CardsPanel.Visibility = Visibility.Visible;
        ExportButton.IsEnabled = true;
        RenderReport(_data);
    }

    private void RenderReport(WorkOrderReportsData data)
    {
        CardsPanel.Children.Clear();
        var statusBars = new[] { "Draft", "Assigned", "InProgress" }
            .Select(k => (WorkOrderStatus.FromKey(k).Display, data.CountByStatus.GetValueOrDefault(k)));
        CardsPanel.Children.Add(BuildBarCard("Open by Status", nameof(Reports.Elements.SummaryCardStatus), statusBars));

        var priorityBars = new[] { "High", "Medium", "Low" }
            .Select(p => (p, data.CountByPriority.GetValueOrDefault(p)));
        CardsPanel.Children.Add(BuildBarCard("Open by Priority", nameof(Reports.Elements.SummaryCardPriority), priorityBars));

        var buildingBars = data.CountByBuilding.OrderByDescending(kv => kv.Value).Take(6).Select(kv => (kv.Key, kv.Value));
        CardsPanel.Children.Add(BuildBarCard("Open by Building", nameof(Reports.Elements.SummaryCardBuilding), buildingBars));

        CardsPanel.Children.Add(BuildCompletedCard(data));
        CardsPanel.Children.Add(BuildWeeklyCard(data));
        CardsPanel.Children.Add(BuildOverdueCard(data));
    }

    private static Border BuildBarCard(string title, string testId, IEnumerable<(string Label, int Value)> entries)
    {
        var list = entries.ToList();
        var max = Math.Max(1, list.Count > 0 ? list.Max(e => e.Value) : 1);
        var panel = new StackPanel { Spacing = 8, Padding = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        if (list.Count == 0)
        {
            panel.Children.Add(new TextBlock { Text = "No buildings assigned" });
        }

        foreach (var (label, value) in list)
        {
            panel.Children.Add(BuildBarRow(label, value, max));
        }

        var card = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Child = panel };
        AutomationProperties.SetAutomationId(card, testId);
        return card;
    }

    private static Grid BuildBarRow(string label, int value, int max)
    {
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        var bar = new ProgressBar { Minimum = 0, Maximum = max, Value = value, VerticalAlignment = VerticalAlignment.Center };
        var valBlock = new TextBlock { Text = value.ToString(CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetColumn(bar, 1);
        Grid.SetColumn(valBlock, 2);
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(bar);
        row.Children.Add(valBlock);
        return row;
    }

    private static Border BuildCompletedCard(WorkOrderReportsData data)
    {
        var note = data.AverageDaysToClose.HasValue
            ? $"Avg. {data.AverageDaysToClose.Value.ToString("0.0", CultureInfo.InvariantCulture)} days to close"
            : "No recent closures";
        return BuildKpiCard("Completed (30 days)", $"{data.CompletedLast30Days} Work orders", note, nameof(Reports.Elements.SummaryCardCompletedLast30));
    }

    private static Border BuildWeeklyCard(WorkOrderReportsData data) =>
        BuildBarCard(
            "Completed per week (8 weeks)",
            nameof(Reports.Elements.ChartCompletedPerWeek),
            data.CompletedPerWeek.Select(w => (w.WeekEndingDate.ToString("M/d", CultureInfo.InvariantCulture), w.Count)));

    private static Border BuildOverdueCard(WorkOrderReportsData data) =>
        BuildKpiCard("Overdue now", data.OverdueCount.ToString(CultureInfo.InvariantCulture), "action needed", nameof(Reports.Elements.KpiOverdue));

    private static Border BuildKpiCard(string title, string value, string note, string testId)
    {
        var panel = new StackPanel { Spacing = 4, Padding = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = value, FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        panel.Children.Add(new TextBlock { Text = note });
        var card = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Child = panel };
        AutomationProperties.SetAutomationId(card, testId);
        return card;
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        if (_data is null) return;
        var fileName = $"reports-{DateOnly.FromDateTime(_clock.GetUtcNow().DateTime):yyyyMMdd}.csv";
        BrowserInterop.DownloadCsv(fileName, WorkOrderReportsExporter.ToCsv(_data));
    }
}
