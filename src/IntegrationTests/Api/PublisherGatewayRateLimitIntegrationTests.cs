using System.Net;
using System.Net.Http.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Remoting;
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
                ["ApiKeyAuthentication:Enabled"] = "false",
                ["ApiRateLimiting:PermitLimit"] = "1",
                ["ApiRateLimiting:WindowSeconds"] = "1",
                ["ApiRateLimiting:SegmentsPerWindow"] = "1"
            })));
        _client = _onePermit.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _onePermit?.Dispose();
        _factory?.Dispose();
    }

    /// <summary>The factory's limiter allows one request a second and the fixture's tests share it: start each in a fresh window.</summary>
    [SetUp]
    public async Task SetUp() => await Task.Delay(TimeSpan.FromSeconds(1.2));

    [Test]
    public async Task SendToTopic_When_TheLimiterRefusesTheFirstPost_AnswersAfterTheWait()
    {
        using var spentPermit = await _client!.PostAsJsonAsync(PublisherGateway.ApiRelativeUrl, Ping());
        spentPermit.StatusCode.ShouldBe(HttpStatusCode.OK);
        var gateway = new PublisherGateway(_client!);

        var answer = await gateway.SendToTopic(Ping());

        answer.ShouldNotBeNull().GetBodyObject().ShouldBeOfType<HealthStatus>();
    }

    [Test]
    public async Task Post_When_TwoSignedInUsersShareAnAddress_LimitsEachUserOnItsOwn()
    {
        var jane = await StatusOfPostAs("jane");
        var joe = await StatusOfPostAs("joe");
        var janeAgain = await StatusOfPostAs("jane");

        (jane, joe, janeAgain).ShouldBe((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests));
    }

    private async Task<HttpStatusCode> StatusOfPostAs(string userName)
    {
        // Construct then assign Content so a Content factory throw cannot skip Dispose.
        using var request = new HttpRequestMessage(HttpMethod.Post, PublisherGateway.ApiRelativeUrl);
        request.Content = JsonContent.Create(Ping());
        request.Headers.Add(FeatureFlagUserHeader.Name, FeatureFlagUserHeader.Encode(userName));
        using var response = await _client!.SendAsync(request);
        return response.StatusCode;
    }

    private static WebServiceMessage Ping() => new(new HealthCheckRemotableRequest());
}
