using System.Net;
using System.Net.Http.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Client;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// The client gateway against the real single-API route behind a limiter that allows one request a second: a post the
/// limiter refuses is posted again after the wait and answered, where it used to throw out of the page that made it.
/// </summary>
[TestFixture]
public class PublisherGatewayRateLimitIntegrationTests
{
    private OnePermitWebApplicationFactory? _factory;
    private HttpClient? _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new OnePermitWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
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
