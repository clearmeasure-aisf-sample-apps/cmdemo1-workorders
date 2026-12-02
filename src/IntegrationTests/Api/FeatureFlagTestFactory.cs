using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

/// <summary>
/// Hosts <c>UI.Server</c> on an isolated in-memory SQLite database with one or more feature flag overrides.
/// </summary>
public sealed class FeatureFlagTestFactory : WebApplicationFactory<UiServerWebApplicationMarker>
{
    private readonly IReadOnlyDictionary<string, string?> _overrides;
    private readonly string _connectionString;
    private readonly SqliteConnection _sharedMemoryHold;

    public FeatureFlagTestFactory(string flagKey, bool enabled)
        : this(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [$"FeatureFlags:{flagKey}"] = enabled ? "true" : "false"
        })
    {
    }

    private FeatureFlagTestFactory(IReadOnlyDictionary<string, string?> overrides)
    {
        _overrides = overrides;
        _connectionString = $"Data Source=ff-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _sharedMemoryHold = new SqliteConnection(_connectionString);
        _sharedMemoryHold.Open();
    }

    public async Task<HttpResponseMessage> PostSingleApiAsync(IRemotableRequest request)
    {
        using var client = CreateClient();
        return await client.PostAsJsonAsync("/api/blazor-wasm-single-api", new WebServiceMessage(request));
    }

    public async Task SendAsync(IRemotableRequest request)
    {
        using var scope = Services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();
        await bus.Send(request);
    }

    public static async Task ShouldBeForbiddenFeatureAsync(HttpResponseMessage response, string expectedFeature)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("feature").GetString().ShouldBe(expectedFeature);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:SqlConnectionString", _connectionString);
        builder.ConfigureAppConfiguration((_, config) =>
        {
            var settings = new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["ConnectionStrings:SqlConnectionString"] = _connectionString,
                ["AI_OpenAI_ApiKey"] = "",
                ["AI_OpenAI_Url"] = "",
                ["AI_OpenAI_Model"] = "",
                ["ApiKeyAuthentication:Enabled"] = "false",
                ["ApiKeyAuthentication:ValidationKey"] = ""
            };
            foreach (var pair in _overrides)
            {
                settings[pair.Key] = pair.Value;
            }

            config.AddInMemoryCollection(settings);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sharedMemoryHold.DisposeAsync();
    }
}
