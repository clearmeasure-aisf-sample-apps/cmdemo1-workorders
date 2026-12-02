using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class Wave1FeatureFlagIntegrationTests
{
    [TestCaseSource(nameof(GatedRequests))]
    public async Task SingleApi_Should_Return403Problem_When_FlagIsOff(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FlagWebApplicationFactory(flagKey, enabled: false);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/blazor-wasm-single-api", new WebServiceMessage(request));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("feature").GetString().ShouldBe(flagKey);
    }

    [TestCaseSource(nameof(GatedRequests))]
    public async Task Send_Should_ThrowFeatureDisabled_When_FlagIsOff(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FlagWebApplicationFactory(flagKey, enabled: false);
        using var scope = factory.Services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var ex = await Should.ThrowAsync<FeatureDisabledException>(() => bus.Send(request));

        ex.FeatureName.ShouldBe(flagKey);
    }

    [TestCaseSource(nameof(GatedRequests))]
    public async Task SingleApi_Should_Return200_When_FlagIsOn(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FlagWebApplicationFactory(flagKey, enabled: true);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/blazor-wasm-single-api", new WebServiceMessage(request));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static IEnumerable<TestCaseData> GatedRequests()
    {
        yield return new TestCaseData(FeatureFlagNames.StatusHistory, new WorkOrderStatusHistoryQuery(Guid.NewGuid()))
            .SetName("StatusHistory_Gated");
        yield return new TestCaseData(FeatureFlagNames.SlaHealthCard, new SlaHealthQuery())
            .SetName("SlaHealthCard_Gated");
        yield return new TestCaseData(FeatureFlagNames.Reports, new WorkOrderReportsQuery())
            .SetName("Reports_Gated");
        yield return new TestCaseData(FeatureFlagNames.NotificationsPanel, new NotificationsPanelQuery("tlovejoy"))
            .SetName("NotificationsPanel_Gated");
    }

    private sealed class FlagWebApplicationFactory : WebApplicationFactory<UiServerWebApplicationMarker>
    {
        private readonly string _flagKey;
        private readonly bool _enabled;
        private readonly string _connectionString;
        private readonly SqliteConnection _sharedMemoryHold;

        public FlagWebApplicationFactory(string flagKey, bool enabled)
        {
            _flagKey = flagKey;
            _enabled = enabled;
            _connectionString = $"Data Source=wave1-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
            _sharedMemoryHold = new SqliteConnection(_connectionString);
            _sharedMemoryHold.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:SqlConnectionString", _connectionString);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SqlConnectionString"] = _connectionString,
                    ["AI_OpenAI_ApiKey"] = "",
                    ["AI_OpenAI_Url"] = "",
                    ["AI_OpenAI_Model"] = "",
                    ["ApiKeyAuthentication:Enabled"] = "false",
                    ["ApiKeyAuthentication:ValidationKey"] = "",
                    [$"FeatureFlags:{_flagKey}"] = _enabled ? "true" : "false"
                });
            });
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _sharedMemoryHold.DisposeAsync();
        }
    }
}
