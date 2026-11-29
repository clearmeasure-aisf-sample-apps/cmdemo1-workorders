using ClearMeasure.Bootcamp.Core.Model;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClearMeasure.Bootcamp.DataAccess.Mappings;

/// <summary>
/// Maps <see cref="WorkOrderStatus"/> to its immutable <c>Code</c> (<c>nchar(3)</c> trimmed) and
/// reconstructs the canonical singleton via <see cref="WorkOrderStatus.FromCode"/>, so EF materialization
/// never mutates the singletons.
/// </summary>
public class WorkOrderStatusConverter() : ValueConverter<WorkOrderStatus, string>(v => v.Code,
    v => WorkOrderStatus.FromCode(v));