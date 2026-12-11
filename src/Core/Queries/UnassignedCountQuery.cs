using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Number of work orders still awaiting assignment (Draft status), feeding the NavMenu
/// unassigned-work-orders badge.
/// </summary>
public record UnassignedCountQuery : IRequest<UnassignedCountResponse>, IRemotableRequest;