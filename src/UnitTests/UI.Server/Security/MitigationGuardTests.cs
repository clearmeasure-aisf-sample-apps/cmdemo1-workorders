using System.Text.Json;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Server.LiveTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Security;

/// <summary>
/// Proves two more STRIDE mitigations the threat model names: the CORS policy is only active when origins are
/// configured, and the <c>GET /_telemetry</c> snapshot carries numbers only (no path, header, username or SQL text).
/// </summary>
[TestFixture]
public class MitigationGuardTests
{
    [Test]
    public void Should_BeActive_WhenCorsIsEnabledAndOriginsAreConfigured()
    {
        var services = CorsServices(enabled: true, origins: ["https://allowed.example"]);

        services.IsServerCorsActive().ShouldBeTrue();
    }

    [Test]
    public void Should_NotBeActive_WhenCorsIsDisabled()
    {
        var services = CorsServices(enabled: false, origins: ["https://allowed.example"]);

        services.IsServerCorsActive().ShouldBeFalse();
    }

    [Test]
    public void Should_NotBeActive_WhenCorsHasNoOrigins()
    {
        var services = CorsServices(enabled: true, origins: []);

        services.IsServerCorsActive().ShouldBeFalse();
    }

    [Test]
    public void Telemetry_Snapshot_ShouldCarryOnlyNumbersAndTheStartTimestamp()
    {
        var snapshot = new LiveTelemetrySnapshot(
            60,
            new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new RequestCounts(10, 4, 6, 1, 12),
            new ProbeCounts(3, 2),
            new SqlCounts(20, 18, 2, 40),
            new HttpClientCounts(5),
            new ProcessVitals(12.5, 512, 256, 8, 2, 0, 3600));
        var json = JsonSerializer.Serialize(snapshot, SnapshotJsonOptions.Web);
        using var document = JsonDocument.Parse(json);

        var stringValues = StringValues(document.RootElement);

        stringValues.Count.ShouldBe(1);
        stringValues.Single().ShouldMatch(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$");
    }

    private static ServiceProvider CorsServices(bool enabled, string[] origins)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IOptions<ServerCorsOptions>>(
            Options.Create(new ServerCorsOptions
            {
                Enabled = enabled,
                AllowedOrigins = origins
            }));
        return services.BuildServiceProvider();
    }

    private static List<string> StringValues(JsonElement element)
    {
        var values = new List<string>();
        CollectStrings(element, values);
        return values;
    }

    private static void CollectStrings(JsonElement element, List<string> values)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                values.Add(element.GetString()!);
                break;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    CollectStrings(property.Value, values);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectStrings(item, values);
                }
                break;
        }
    }

    private static class SnapshotJsonOptions
    {
        public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    }
}
