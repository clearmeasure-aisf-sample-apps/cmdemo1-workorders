using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Serializes and deserializes <see cref="WorkOrderStatus"/> by its <see cref="WorkOrderStatus.Key"/>
/// (JSON string form) rather than by its object shape.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="WorkOrderStatus.Key"/> is the JSON wire identity. On write, the converter writes the
/// <see cref="WorkOrderStatus.Key"/> (or the empty string for the empty state). On read, the converter
/// resolves the JSON string via <see cref="WorkOrderStatus.FromKey"/>.
/// </para>
/// <para>
/// <see cref="WorkOrderStatus.Code"/> is the database identity and must never be written to the JSON wire.
/// </para>
/// <para>
/// <see cref="WorkOrderStatus.FriendlyName"/> and <see cref="WorkOrderStatus.Display"/> are display-only
/// and must never be written to the JSON wire.
/// </para>
/// </remarks>
// ReSharper disable once ClassNeverInstantiated.Global -- instantiated by System.Text.Json via [JsonConverter] on WorkOrderStatus
public class WorkOrderStatusJsonConverter : JsonConverter<WorkOrderStatus>
{
    public override WorkOrderStatus Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        var key = reader.GetString();
        return WorkOrderStatus.FromKey(key);
    }

    public override void Write(Utf8JsonWriter writer, WorkOrderStatus value, JsonSerializerOptions options)
    {
        // An empty state (None / transient Code == "") serializes as an empty key.
        writer.WriteStringValue(value.IsEmpty ? string.Empty : value.Key);
    }
}
