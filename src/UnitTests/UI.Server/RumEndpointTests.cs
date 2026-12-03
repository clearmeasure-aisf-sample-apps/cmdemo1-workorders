using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Shouldly;
using System.Net;
using System.Net.Http.Json;
using ClearMeasure.Bootcamp.UI.Server.Rum;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RumEndpointTests
{
    [Test]
    public async Task Should_ReturnNotFound_WhenFlagIsOff()
    {
        await using var factory = new RumFlagWebApplicationFactory(enabled: false);
        using var client = factory.CreateClient();
        var beacon = new RumBeacon { Route = "/x/5", TtfbMs = 12 };

        var response = await client.PostAsJsonAsync("/_rum", beacon);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Should_ReturnNoContent_WhenFlagIsOnAndBeaconIsValid()
    {
        await using var factory = new RumFlagWebApplicationFactory(enabled: true);
        using var client = factory.CreateClient();
        var beacon = new RumBeacon { Route = "/x/5", TtfbMs = 12, DomContentLoadedMs = 34, LoadMs = 56, LcpMs = 78, Cls = 0.1 };

        var response = await client.PostAsJsonAsync("/_rum", beacon);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task Should_ReturnContentTooLarge_WhenFlagIsOnAndBodyExceedsLimit()
    {
        await using var factory = new RumFlagWebApplicationFactory(enabled: true);
        using var client = factory.CreateClient();

        // 4097 bytes: one over the endpoint's 4096-byte body limit.
        var response = await client.PostAsync("/_rum", new ByteArrayContent(new byte[4097]));

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    [Test]
    public async Task Should_ReturnBadRequest_WhenFlagIsOnAndBodyIsNotJson()
    {
        await using var factory = new RumFlagWebApplicationFactory(enabled: true);
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/_rum", new StringContent("not json"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static IEnumerable<object[]> InvalidBeacons() =>
    [
        [new RumBeacon { Route = "workorder" }],
        [new RumBeacon { Route = "/x", TtfbMs = -1 }],
        [new RumBeacon { Route = "/x", TtfbMs = 600001 }],
        [new RumBeacon { Route = "/x", Cls = 101 }]
    ];

    [TestCaseSource(nameof(InvalidBeacons))]
    public async Task Should_ReturnBadRequest_WhenFlagIsOnAndBeaconIsInvalid(RumBeacon beacon)
    {
        await using var factory = new RumFlagWebApplicationFactory(enabled: true);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/_rum", beacon);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private sealed class RumFlagWebApplicationFactory(bool enabled) : WebApplicationFactory<UiServerWebApplicationMarker>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:SqlConnectionString", "Data Source=:memory:");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SqlConnectionString"] = "Data Source=:memory:",
                    ["AI_OpenAI_ApiKey"] = "",
                    ["AI_OpenAI_Url"] = "",
                    ["AI_OpenAI_Model"] = "",
                    ["ApiKeyAuthentication:Enabled"] = "false",
                    ["ApiKeyAuthentication:ValidationKey"] = "",
                    [$"FeatureFlags:{FeatureFlagNames.RumBeacon}"] = enabled ? "true" : "false"
                });
            });
        }
    }
}
