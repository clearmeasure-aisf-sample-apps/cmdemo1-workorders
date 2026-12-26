using ClearMeasure.Bootcamp.Core.FeatureFlags;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Returns, for every vendor, how many work orders are currently waiting on it. Work orders that
/// are not waiting contribute a count of zero.
/// Requires <see cref="FeatureFlagNames.WaitingOnVendor"/>.
/// </summary>
[RequiresFeature(FeatureFlagNames.WaitingOnVendor)]
public record VendorPendingWorkOrderCountQuery : IRequest<VendorPendingWorkOrderCount[]>, IRemotableRequest;