using System.Net;
using System.Net.Http.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Client;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// The client gateway against the real single-API route behind a limiter that allows one request a second: a post the
/// limiter refuses is posted again after the wait and answered, where it used to throw out of the page that made it.
/// </summary>
[TestFixture]
public class PublisherGatewayRateLimitIntegrationTests
{
    private DetailedHealthWebApplicationFactory? _factory;
    private WebApplicationFactory<UiServerWebApplicationMarker>? _onePermit;
    private HttpClient? _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new DetailedHealthWebApplicationFactory();
        _onePermit = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ApiRateLimiting:PermitLimit"] = "1",
                ["ApiRateLimiting:WindowSeconds"] = "1",
                ["ApiRateLimiting:SegmentsPerWindow"] = "1"
            })));
        _client = _onePermit.CreateClient();
        _client.DefaultRequestHeaders.Add(ApiKeyConstants.HeaderName, DetailedHealthWebApplicationFactory.IntegrationApiKey);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _onePermit?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task SendToTopic_When_TheLimiterRefusesTheFirstPost_AnswersAfterTheWait()
    {
        using var spentPermit = await _client!.PostAsJsonAsync(PublisherGateway.ApiRelativeUrl, Ping());
        spentPermit.StatusCode.ShouldBe(HttpStatusCode.OK);
        var gateway = new PublisherGateway(_client!);

        var answer = await gateway.SendToTopic(Ping());

        answer.ShouldNotBeNull().GetBodyObject().ShouldBeOfType<HealthStatus>();
    }

    private static WebServiceMessage Ping() => new(new HealthCheckRemotableRequest());
}
