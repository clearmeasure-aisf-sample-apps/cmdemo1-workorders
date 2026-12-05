using System.Diagnostics.Metrics;
using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.DataAccess.Teeing;

/// <summary>
/// Scientist-pattern tee for <see cref="WorkOrderCountByStatusQuery"/>: when enabled, runs the
/// candidate query next to the control and records any mismatch. The control result is always
/// returned; the candidate can never change or throw into the control path.
/// </summary>
public sealed class StatusCountsTeeBehavior(
    WorkOrderCountByStatusCandidate candidate,
    IConfiguration configuration,
    ILogger<StatusCountsTeeBehavior> logger) :
    IPipelineBehavior<WorkOrderCountByStatusQuery, Dictionary<string, int>>
{
    private const string EnabledKey = "Teeing:StatusCounts:Enabled";
    private const string ExperimentName = "status-counts";

    private static readonly Meter Meter = new("ClearMeasure.Bootcamp.Teeing");
    private static readonly Counter<int> MismatchCounter =
        Meter.CreateCounter<int>("workorders.tee.mismatches");

    /// <summary>Runs the control pipeline; when teeing is enabled, compares the candidate and returns the control.</summary>
    public async Task<Dictionary<string, int>> Handle(
        WorkOrderCountByStatusQuery request,
        RequestHandlerDelegate<Dictionary<string, int>> next,
        CancellationToken cancellationToken)
    {
        var control = await next();
        if (IsEnabled())
        {
            await TeeAsync(control, cancellationToken);
        }

        return control;
    }

    private bool IsEnabled() => configuration.GetValue<bool>(EnabledKey);

    private async Task TeeAsync(Dictionary<string, int> control, CancellationToken cancellationToken)
    {
        try
        {
            var mismatched = await FindMismatchedKeysAsync(control, cancellationToken);
            RecordMismatch(mismatched);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "TeeCandidateFailed {Experiment}", ExperimentName);
        }
    }

    private async Task<IReadOnlyList<string>> FindMismatchedKeysAsync(Dictionary<string, int> control, CancellationToken cancellationToken)
    {
        var candidateResult = await candidate.CountAsync(cancellationToken);
        return TeeComparison.MismatchedKeys(control, candidateResult);
    }

    private void RecordMismatch(IReadOnlyList<string> mismatchedKeys)
    {
        if (mismatchedKeys.Count == 0)
        {
            return;
        }

        MismatchCounter.Add(mismatchedKeys.Count, new KeyValuePair<string, object?>("experiment", ExperimentName));
        logger.LogWarning("TeeMismatch {Experiment} {Keys}", ExperimentName, string.Join(",", mismatchedKeys));
    }
}
