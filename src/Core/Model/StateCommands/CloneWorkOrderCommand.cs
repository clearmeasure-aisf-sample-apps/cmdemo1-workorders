using MediatR;

namespace ClearMeasure.Bootcamp.Core.Model.StateCommands;

/// <summary>
/// Clones an existing work order, whatever its status, into a new Draft work order created by
/// <see cref="CreatorId"/>. Only Title, Description and RoomNumber are copied.
/// </summary>
public record CloneWorkOrderCommand(Guid SourceWorkOrderId, Guid CreatorId)
    : IRequest<CloneWorkOrderResult>, IRemotableRequest
{
    /// <summary>
    /// Builds the new Draft: copies Title, Description and RoomNumber from <paramref name="source"/>, takes the
    /// given <paramref name="number"/> and <paramref name="createdDate"/>, and leaves the assignee, assigned,
    /// completed and waiting-on-vendor values empty.
    /// </summary>
    public static WorkOrder CreateClone(WorkOrder source, Employee creator, string number, DateTime createdDate) =>
        new()
        {
            Title = source.Title,
            Description = source.Description,
            RoomNumber = source.RoomNumber,
            Number = number,
            Creator = creator,
            Status = WorkOrderStatus.Draft,
            CreatedDate = createdDate,
            Assignee = null,
            AssignedDate = null,
            CompletedDate = null,
            WaitingOnVendorSince = null,
            VendorId = null
        };
}

