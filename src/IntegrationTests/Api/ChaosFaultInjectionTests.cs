using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Server.Chaos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// End-to-end chaos fault injection experiments against the full UI.Server host with the
/// <c>chaos-fault-injection</c> flag enabled via configuration. Proves:
/// <list type="bullet">
/// <item>error fault → 500 ProblemDetails with no exception message/stack trace in the body.</item>
/// <item>db fault on a search query → same, and <c>/_healthcheck</c> still answers.</item>
/// <item>latency fault with a short timeout policy → the timeout middleware fires (504).</item>
/// </list>
/// </summary>
[TestFixture]
[Explicit("Starts full app")]
public class ChaosFaultInjectionTests
{
    [Test]
    public async Task Should_Return500ProblemWithoutStackTrace_When_ErrorFaultInjected()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.ChaosFaultInjection, enabled: true);
        using var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/blazor-wasm-single-api")
        {
            Content = JsonContent.Create(new WebServiceMessage(new FeatureFlagsQuery()))
        };
        request.Headers.Add(ChaosFaultInjectionMiddleware.HeaderName, "error");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var contentType = response.Content.Headers.ContentType?.MediaType;
        contentType.ShouldBe("application/problem+json");
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("at ClearMeasure");
        body.ShouldNotContain("ChaosInjectedException");
        body.ShouldNotContain("Stack Trace");
        using var doc = JsonDocument.Parse(body);
        doc.RootElement.GetProperty("status").GetInt32().ShouldBe(500);
        doc.RootElement.GetProperty("title").GetString().ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task Should_Return500Problem_When_DbFaultInjectedOnSearchQuery()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.ChaosFaultInjection, enabled: true);
        using var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/blazor-wasm-single-api")
        {
            Content = JsonContent.Create(new WebServiceMessage(new WorkOrderSpecificationQuery()))
        };
        request.Headers.Add(ChaosFaultInjectionMiddleware.HeaderName, "db");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("ChaosInjectedException");
        body.ShouldNotContain("at ClearMeasure");
    }

    [Test]
    public async Task Should_StillAnswerHealthCheck_When_ChaosHeaderPresent()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.ChaosFaultInjection, enabled: true);
        using var client = factory.CreateClient();

        // Health check must not be affected by the chaos header, even with a large latency value.
        var healthRequest = new HttpRequestMessage(HttpMethod.Get, "/_healthcheck");
        healthRequest.Headers.Add(ChaosFaultInjectionMiddleware.HeaderName, "latency:30000");

        using var healthResponse = await client.SendAsync(healthRequest);

        healthResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Return504_When_LatencyFaultExceedsRequestTimeout()
    {
        await using var factory = new ShortTimeoutChaosFactory();
        using var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/ping");
        request.Headers.Add(ChaosFaultInjectionMiddleware.HeaderName, "latency:3000");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.GatewayTimeout);
    }

    [Test]
    public async Task Should_PassThrough_When_FlagIsOffAndHeaderPresent()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.ChaosFaultInjection, enabled: false);
        using var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/blazor-wasm-single-api")
        {
            Content = JsonContent.Create(new WebServiceMessage(new FeatureFlagsQuery()))
        };
        request.Headers.Add(ChaosFaultInjectionMiddleware.HeaderName, "error");

        using var response = await client.SendAsync(request);

        // Flag off → no fault injected → request succeeds.
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>
    /// Factory with the chaos flag on and a 1-second API request timeout, for the latency-timeout experiment.
    /// Uses <c>ConfigureTestServices</c> to override the timeout options, avoiding the shared
    /// <c>ConfigureAppConfiguration</c> pattern used by other test factories.
    /// </summary>
    private sealed class ShortTimeoutChaosFactory : WebApplicationFactory<UiServerWebApplicationMarker>
    {
        private readonly SqliteConnection _hold;
        private readonly string _cs;

        public ShortTimeoutChaosFactory()
        {
            _cs = $"Data Source=chaos-to-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
            _hold = new SqliteConnection(_cs);
            _hold.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:SqlConnectionString", _cs);
            builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(
                new Dictionary<string, string?> { ["FeatureFlags:chaos-fault-injection"] = "true" }));
            builder.ConfigureTestServices(services =>
            {
                services.Configure<ApiRequestTimeoutOptions>(o =>
                {
                    o.Enabled = true;
                    o.TimeoutSeconds = 1;
                });
            });
        }

        public override ValueTask DisposeAsync()
        {
            _hold.Dispose();
            return base.DisposeAsync();
        }
    }
}
