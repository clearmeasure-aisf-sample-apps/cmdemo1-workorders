using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Components.Search;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

public partial class Reports : AppComponentBase
{
    [Inject] private TimeProvider Clock { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;
    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    private WorkOrderReportsData? Data { get; set; }
    private bool _unavailable;
    private bool _csvExportEnabled;

    private bool ShowExportButton => !_unavailable && _csvExportEnabled;

    private bool CanExport => Data != null && _csvExportEnabled;

    public enum Elements
    {
        ReportsTitle,
        ReportsSubtitle,
        ExportButton,
        SummaryCardStatus,
        SummaryCardPriority,
        SummaryCardBuilding,
        SummaryCardCompletedLast30,
        ChartCompletedPerWeek,
        KpiOverdue
    }

    protected override async Task OnInitializedAsync()
    {
        _csvExportEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.CsvExport);
        if (!await FeatureFlags.IsEnabledAsync(FeatureFlagNames.Reports))
        {
            _unavailable = true;
            return;
        }

        Data = await Bus.Send(new WorkOrderReportsQuery());
    }

    private async Task ExportAsync()
    {
        if (!CanExport)
        {
            return;
        }

        var csv = WorkOrderReportsExporter.ToCsv(Data!);
        var fileName = $"reports-{DateOnly.FromDateTime(Clock.GetUtcNow().DateTime):yyyyMMdd}.csv";

        await using var script = new SearchPageScript(Js);
        await script.DownloadCsvAsync(fileName, csv);
    }
}
