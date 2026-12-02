using System.Net;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
[Explicit("Starts full app")]
public class FeatureFlagActionFilterIntegrationTests
{
    [Test]
    public async Task Endpoint_Should_Return403Problem_When_ControllerFlagIsOff()
    {
        await using var factory = new FilterProbeWebApplicationFactory(vendorManagement: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/test-feature-probe");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("status").GetInt32().ShouldBe(403);
        problem.RootElement.GetProperty("title").GetString().ShouldBe("Feature disabled");
        problem.RootElement.GetProperty("feature").GetString().ShouldBe(FeatureFlagNames.VendorManagement);
    }

    [Test]
    public async Task Endpoint_Should_Return200_When_ControllerFlagIsOn()
    {
        await using var factory = new FilterProbeWebApplicationFactory(vendorManagement: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/test-feature-probe");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("ok");
    }

    private sealed class FilterProbeWebApplicationFactory(bool vendorManagement)
        : WebApplicationFactory<UiServerWebApplicationMarker>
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
                    [$"FeatureFlags:{FeatureFlagNames.VendorManagement}"] = vendorManagement ? "true" : "false"
                });
            });
            builder.ConfigureTestServices(services =>
            {
                services.AddControllers().AddApplicationPart(typeof(FilterProbeController).Assembly);
            });
        }
    }
}
