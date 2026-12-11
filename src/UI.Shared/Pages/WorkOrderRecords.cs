using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Models;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

/// <summary>
/// What the manage page shows beneath a saved work order: its attachments, its status history, and whether the
/// viewer may remove attachments. A work order not yet saved has none.
/// </summary>
internal sealed record WorkOrderRecords(
    WorkOrderAttachment[] Attachments,
    WorkOrderStatusChange[] History,
    bool CanRemoveAttachments)
{
    public static readonly WorkOrderRecords None = new([], [], false);

    /// <summary>Loads the records the enabled features show for <paramref name="workOrder"/>.</summary>
    public static Task<WorkOrderRecords> LoadAsync(
        IBus bus, WorkOrderManageFlags flags, WorkOrder workOrder, Employee viewer) =>
        workOrder.Id == Guid.Empty ? Task.FromResult(None) : LoadSavedAsync(bus, flags, workOrder, viewer);

    /// <summary>The attachments of a saved work order; none when attachments are switched off.</summary>
    public static Task<WorkOrderAttachment[]> LoadAttachmentsAsync(
        IBus bus, WorkOrderManageFlags flags, Guid workOrderId) =>
        flags.WorkOrderAttachments
            ? bus.Send(new WorkOrderAttachmentsQuery(workOrderId))
            : Task.FromResult<WorkOrderAttachment[]>([]);

    private static async Task<WorkOrderRecords> LoadSavedAsync(
        IBus bus, WorkOrderManageFlags flags, WorkOrder workOrder, Employee viewer)
    {
        var attachments = await LoadAttachmentsAsync(bus, flags, workOrder.Id);
        var history = await LoadHistoryAsync(bus, flags, workOrder.Id);
        var canRemove = flags.WorkOrderAttachments && RemoveAttachmentCommand.CanRemove(workOrder, viewer);
        return new WorkOrderRecords(attachments, history, canRemove);
    }

    private static Task<WorkOrderStatusChange[]> LoadHistoryAsync(
        IBus bus, WorkOrderManageFlags flags, Guid workOrderId) =>
        flags.StatusHistory
            ? bus.Send(new WorkOrderStatusHistoryQuery(workOrderId))
            : Task.FromResult<WorkOrderStatusChange[]>([]);
}
