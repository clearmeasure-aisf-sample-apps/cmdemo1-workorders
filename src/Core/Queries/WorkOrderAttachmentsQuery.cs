using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

[RequiresFeature(FeatureFlagNames.WorkOrderAttachments)]
public record WorkOrderAttachmentsQuery(Guid WorkOrderId) : IRequest<WorkOrderAttachment[]>, IRemotableRequest;
