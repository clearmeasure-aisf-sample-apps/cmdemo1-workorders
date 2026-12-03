using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

[RequiresFeature(FeatureFlagNames.NotificationsPanel)]
public record NotificationsPanelQuery(string? UserName) : IRequest<NotificationsSummary>, IRemotableRequest;

/// <summary>
/// Notification lists for the shell bell panel (overdue, newly assigned, created-by-me changes).
/// </summary>
public record NotificationsSummary(
    WorkOrder[] OverdueAndDueToday,
    WorkOrder[] NewlyAssignedLast7Days,
    WorkOrder[] CreatedByMeStatusChangedLast7Days);
