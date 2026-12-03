using System.Text.Json;
using BenchmarkDotNet.Attributes;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.Core.Model;

namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// Benchmarks the JSON serialization of the <see cref="WebServiceMessage"/> envelope around a
/// work-order array, and a full round trip back through System.Text.Json.
/// </summary>
[MemoryDiagnoser]
public class WorkOrderSerializationBenchmarks
{
    private WorkOrder[]? orders;
    private JsonSerializerOptions? options;

    [Params(100, 10000)]
    public int Count { get; set; }

    /// <summary>
    /// Builds the deterministic work-order array for this parameter.
    /// </summary>
    [GlobalSetup]
    public void BuildFixture()
    {
        orders = WorkOrderData.BuildWorkOrders(Count).ToArray();
        options = new JsonSerializerOptions(JsonSerializerDefaults.General) { IncludeFields = false };
    }

    /// <summary>
    /// Serializes a <see cref="WebServiceMessage"/> envelope around the work-order array and returns the JSON length.
    /// </summary>
    [Benchmark]
    public int SerializeEnvelope()
    {
        var message = new WebServiceMessage(orders!);
        return message.GetJson().Length;
    }

    /// <summary>
    /// Builds the envelope, serializes it, deserializes the JSON back into a
    /// <see cref="WebServiceMessage"/>, resolves the body object, and returns the array length.
    /// </summary>
    [Benchmark]
    public int EnvelopeRoundTrip()
    {
        var message = new WebServiceMessage(orders!);
        var json = message.GetJson();
        var deserialized = JsonSerializer.Deserialize<WebServiceMessage>(json, options!);
        var body = deserialized!.GetBodyObject() as WorkOrder[];
        return body!.Length;
    }
}
