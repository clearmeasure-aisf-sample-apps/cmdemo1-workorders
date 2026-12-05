using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using ClearMeasure.Bootcamp.UI.Server.RateLimiting;
using ClearMeasure.Bootcamp.UnitTests.BuildGates;
using Shouldly;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Configuration;

/// <summary>
/// Proves every section of the shipped appsettings.json validates at startup: binding each section
/// with ValidateDataAnnotations + ValidateOnStart and starting a bare host throws nothing.
/// </summary>
public sealed class AppSettingsValidationTests
{
    /// <summary>Each section of the committed appsettings.json starts the host without throwing.</summary>
    [Test]
    public async Task AppSettingsSectionsShouldValidate()
    {
        var path = RepositoryCheckout.Current.PathOf("src/UI/Server/appsettings.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path).Build();
        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton(configuration);
                BindAndValidate<ApiRateLimitingOptions>(configuration, services, ApiRateLimitingOptions.SectionName);
                BindAndValidate<LlmRequestThrottleOptions>(configuration, services, LlmRequestThrottleOptions.SectionName);
                BindAndValidate<ApiRequestTimeoutOptions>(configuration, services, ApiRequestTimeoutOptions.SectionName);
                BindAndValidate<RequestBodyBufferingOptions>(configuration, services, RequestBodyBufferingOptions.SectionName);
                BindAndValidate<RequestDecompressionBombGuardOptions>(configuration, services, RequestDecompressionBombGuardOptions.SectionName);
                BindAndValidate<CsvImportRowLimitOptions>(configuration, services, CsvImportRowLimitOptions.SectionName);
                BindAndValidate<IdempotencyOptions>(configuration, services, IdempotencyOptions.SectionName);
                BindAndValidate<ApiKeyAuthenticationOptions>(configuration, services, ApiKeyAuthenticationOptions.SectionName);
                BindAndValidate<ServerCorsOptions>(configuration, services, ServerCorsOptions.SectionName);
                BindAndValidate<LlmHealthCheckOptions>(configuration, services, "LlmHealthCheck");
            })
            .Build();
        await host.StartAsync();
        await host.StopAsync();
    }

    /// <summary>Registers one bound options type with ValidateDataAnnotations + ValidateOnStart.</summary>
    private static void BindAndValidate<TOptions>(IConfiguration configuration, IServiceCollection services, string sectionName)
        where TOptions : class
        => services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
}
