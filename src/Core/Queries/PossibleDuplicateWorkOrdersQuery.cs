using ClearMeasure.Bootcamp.Core.Model;
using MediatR;

namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Open work orders whose <see cref="Title"/> matches the given title after trim and
/// case-insensitive comparison. When <see cref="RoomNumber"/> is supplied, the room must also
/// match (case-insensitive). <see cref="ExcludeId"/> (the work order being edited, if any) is
/// never returned. At most <see cref="MaxResults"/> rows, newest first.
/// </summary>
public record PossibleDuplicateWorkOrdersQuery(string Title, string? RoomNumber, Guid ExcludeId)
    : IRequest<WorkOrder[]>, IRemotableRequest
{
    /// <summary>Largest number of matches the query returns.</summary>
    public const int MaxResults = 5;
}