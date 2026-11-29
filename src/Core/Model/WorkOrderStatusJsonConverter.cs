using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Serializes and deserializes <see cref="WorkOrderStatus"/> by its <see cref="WorkOrderStatus.Key"/>
/// (JSON string form) rather than by its object shape.
/// </summary>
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
