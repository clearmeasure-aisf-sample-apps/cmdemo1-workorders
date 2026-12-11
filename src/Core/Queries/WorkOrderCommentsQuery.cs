using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Reads a work order's discussion thread, oldest comment first.
/// </summary>
[RequiresFeature(FeatureFlagNames.WorkOrderComments)]
public record WorkOrderCommentsQuery(Guid WorkOrderId) : IRequest<WorkOrderComment[]>, IRemotableRequest;
