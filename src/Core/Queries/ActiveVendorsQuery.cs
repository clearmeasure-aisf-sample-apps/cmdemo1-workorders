using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Returns the vendors that may be picked when marking a work order as waiting on a vendor:
/// only active vendors, ordered by name ignoring case.
/// Requires <see cref="FeatureFlagNames.WaitingOnVendor"/>.
/// </summary>
[RequiresFeature(FeatureFlagNames.WaitingOnVendor)]
public record ActiveVendorsQuery : IRequest<Vendor[]>, IRemotableRequest;