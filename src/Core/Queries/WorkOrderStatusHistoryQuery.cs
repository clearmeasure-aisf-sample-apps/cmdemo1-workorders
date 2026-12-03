using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

[RequiresFeature(FeatureFlagNames.StatusHistory)]
public record WorkOrderStatusHistoryQuery(Guid WorkOrderId) : IRequest<WorkOrderStatusChange[]>, IRemotableRequest;
