using System.Linq;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class WorkOrderStatusJsonTests
{
    [Test]
    public void ShouldSerializeAndDeserializeWithJsonUsingKey()
    {
        var original = WorkOrderStatus.Complete;
        var json = JsonSerializer.Serialize(original);

        json.ShouldBe("\"Complete\"");
        json.ShouldContain(original.Key);
        RoundTrip<WorkOrderStatus>(json).ShouldBe(original);
    }

    [Test]
    public void WhenComparingRoundTrippedJsonStatusShouldReturnCanonicalInstanceEqualByValue()
    {
        var original = WorkOrderStatus.Complete;
        var json = JsonSerializer.Serialize(original);
        var deserialized = RoundTrip<WorkOrderStatus>(json);

        ReferenceEquals(deserialized, original).ShouldBeTrue();
        (deserialized == original).ShouldBeTrue();
    }

    [Test]
    public void ShouldSerializeNoneAsEmptyJsonStringAndRoundTripToNone()
    {
        var original = WorkOrderStatus.None;
        var json = JsonSerializer.Serialize(original);

        json.ShouldBe("\"\"");

        var deserialized = RoundTrip<WorkOrderStatus>(json);

        deserialized.ShouldBe(original);
        ReferenceEquals(deserialized, WorkOrderStatus.None).ShouldBeTrue();
    }

    [Test]
    public void WhenSerializingAndDeserializingNoneShouldRoundTripToNone()
    {
        var original = WorkOrderStatus.None;
        var json = JsonSerializer.Serialize(original);

        json.ShouldBe("\"\"");
        var deserialized = RoundTrip<WorkOrderStatus>(json);

        deserialized.ShouldBe(original);
        ReferenceEquals(deserialized, original).ShouldBeTrue();
    }

    [TestCaseSource(nameof(AllNonNoneStatuses))]
    public void ShouldSerializeNonNoneStatusesWithUnchangedKeyWireFormat(WorkOrderStatus status)
    {
        var statusJson = JsonSerializer.Serialize(status);
        var keyJson = JsonSerializer.Serialize(status.Key);

        statusJson.ShouldBe(keyJson);

        var deserialized = RoundTrip<WorkOrderStatus>(statusJson);

        ReferenceEquals(deserialized, status).ShouldBeTrue();
    }

    private static T RoundTrip<T>(string json) =>
        JsonSerializer.Deserialize<T>(json)!;

    private static IEnumerable<WorkOrderStatus> AllNonNoneStatuses() =>
        WorkOrderStatus.GetAllItems();
}
