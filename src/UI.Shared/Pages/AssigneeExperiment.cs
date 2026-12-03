using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

/// <summary>
/// A/B experiment state for the manage page assignee picker (see <see cref="Models.AssigneePicker"/>):
/// deterministic bucketing, the workload-sorted variant B list, and the exposure/conversion events
/// behind <see cref="FeatureFlagNames.AbAssignPicker"/>. While the experiment is off, every picker
/// is variant A and no events are logged.
/// </summary>
public sealed class AssigneeExperiment
{
    private readonly IBus _bus;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;
    private string? _variant;
    private DateTimeOffset? _openedUtc;

    /// <summary>Creates the experiment; the flag state is supplied per picker load.</summary>
    public AssigneeExperiment(IBus bus, TimeProvider clock, ILogger logger)
    {
        _bus = bus;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>The resolved variant for the current user; null while the experiment is off.</summary>
    public string? Variant => _variant;

    /// <summary>
    /// Loads the picker options: variant A when the experiment is off or the user is bucketed A,
    /// workload-sorted fulfilers for variant B. Resolves the variant for <paramref name="currentUserName"/>.
    /// </summary>
    public async Task<IReadOnlyList<AssigneeOption>> LoadPickerOptionsAsync(
        string? currentUserName,
        bool experimentEnabled,
        bool teamManagementEnabled)
    {
        _variant = ResolveVariant(currentUserName, experimentEnabled);
        var employees = await _bus.Send(new EmployeeGetAllQuery());
        if (_variant != ExperimentAssignment.VariantB)
        {
            return AssigneePicker.VariantA(employees);
        }

        return AssigneePicker.VariantB(employees, currentUserName!, await OpenWorkloadAsync(teamManagementEnabled));
    }

    /// <summary>Logs the exposure event and starts the conversion stopwatch.</summary>
    public void LogExposure()
    {
        if (_variant == null)
        {
            return;
        }

        _openedUtc = _clock.GetUtcNow();
        _logger.LogInformation(
            "ExperimentExposure {Experiment} {Variant}",
            FeatureFlagNames.AbAssignPicker,
            _variant);
    }

    /// <summary>Logs the conversion event when the selected command is the assign command.</summary>
    public void LogConversion(WorkOrder workOrder, string? selectedCommand)
    {
        if (IsConversion(selectedCommand))
        {
            _logger.LogInformation(
            "ExperimentConversion {Experiment} {Variant} {WorkOrderNumber} {MsFromOpenToAssign}",
            FeatureFlagNames.AbAssignPicker,
            _variant,
            workOrder.Number,
            MsSinceOpened());
        }
    }

    private bool IsConversion(string? selectedCommand) => _variant != null && selectedCommand == DraftToAssignedCommand.Name;

    private static string? ResolveVariant(string? currentUserName, bool experimentEnabled) =>
        experimentEnabled ? VariantFor(currentUserName) : null;

    private static string? VariantFor(string? userName) =>
        userName is null ? null : ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, userName);

    private async Task<IReadOnlyDictionary<string, int>> OpenWorkloadAsync(bool teamManagementEnabled)
    {
        if (!teamManagementEnabled)
        {
            return new Dictionary<string, int>(StringComparer.Ordinal);
        }

        var summaries = await _bus.Send(new EmployeeWorkLoadSummaryQuery());
        return summaries.ToDictionary(summary => summary.Employee.UserName, summary => summary.Load.AssignedAndOpen);
    }

    private double MsSinceOpened() =>
        _openedUtc is { } opened ? (_clock.GetUtcNow() - opened).TotalMilliseconds : 0;
}
