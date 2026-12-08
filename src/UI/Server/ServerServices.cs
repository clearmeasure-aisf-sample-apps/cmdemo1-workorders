using Asp.Versioning;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Import;
using ClearMeasure.Bootcamp.DataAccess.Messaging;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.McpServer.Resources;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Api.Controllers;
using ClearMeasure.Bootcamp.UI.Server.BuildFacts;
using ClearMeasure.Bootcamp.UI.Server.Grpc;
using ClearMeasure.Bootcamp.UI.Server.LiveTelemetry;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using ClearMeasure.Bootcamp.UI.Server.Testing;
using ClearMeasure.Bootcamp.UI.Server.TestSupport;
using ChurchBulletin.ServiceDefaults;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// The services UI.Server registers: the web framework (MVC, API versioning, Razor, Lamar), the request protections
/// in front of the API, response caching and compression, and the embedded MCP server.
/// </summary>
public static class ServerServices
{
    public static void AddServerServices(this WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults();
        builder.Configuration.AddEnvironmentVariables();
        AddWebFramework(builder);
        AddRequestProtections(builder.Services, builder.Configuration);
        AddResponseCaching(builder.Services);
        AddEmbeddedMcpServer(builder.Services);
    }

    private static void AddWebFramework(WebApplicationBuilder builder)
    {
        builder.Services.AddProblemDetails();
        builder.Services.AddControllersWithViews(options => options.Filters.Add<FeatureFlagActionFilter>())
            .AddApplicationPart(typeof(DetailedHealthController).Assembly);
        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
            options.UnsupportedApiVersionStatusCode = StatusCodes.Status400BadRequest;
        }).AddMvc();
        builder.Services.AddRazorPages();
        builder.Host.UseLamar(registry => { registry.IncludeRegistry<UiServiceRegistry>(); });
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddLiveTelemetry();
        builder.Services.AddBuildFacts();
        builder.Services.AddScoped<IDistributedBus, DistributedBus>();
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<GrpcFeatureFlagInterceptor>();
        builder.Services.AddGrpc(options => options.Interceptors.Add<GrpcFeatureFlagInterceptor>());
        builder.Services.AddOptions<LlmHealthCheckOptions>()
            .Bind(builder.Configuration.GetSection("LlmHealthCheck"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddSingleton<IValidateOptions<LlmHealthCheckOptions>, LlmHealthCheckOptionsValidator>();
    }

    /// <summary>Idempotency, rate limits, timeouts, API keys, body size, body buffering, decompression, CORS and the CSV import row cap.
    /// All bound options are validated at startup so an invalid value fails fast instead of on a live request.</summary>
    private static void AddRequestProtections(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<IdempotencyOptions>()
            .Bind(configuration.GetSection(IdempotencyOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IdempotencyProbeState>();
        services.AddApiRateLimiting(configuration);
        services.AddApiRequestTimeouts(configuration);
        services.AddOptions<ApiKeyAuthenticationOptions>()
            .Bind(configuration.GetSection(ApiKeyAuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddTestSupport();
        services.AddRequestDecompressionBombGuard(configuration);
        services.AddOptions<RequestBodyBufferingOptions>()
            .Bind(configuration.GetSection(RequestBodyBufferingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<RequestBodySizeGuardOptions>()
            .Bind(configuration.GetSection(RequestBodySizeGuardOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddServerCors(configuration);
        AddCsvImportRowLimit(services, configuration);
    }

    /// <summary>Binds <see cref="CsvImportRowLimitOptions"/>, validates it at startup, and registers the bulk-import <see cref="CsvImportRowLimitGuard"/>.</summary>
    private static void AddCsvImportRowLimit(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CsvImportRowLimitOptions>()
            .Bind(configuration.GetSection(CsvImportRowLimitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(sp => new CsvImportRowLimitGuard(sp.GetRequiredService<IOptions<CsvImportRowLimitOptions>>().Value.MaxRows));
    }

    private static void AddResponseCaching(IServiceCollection services)
    {
        services.AddOutputCache(HotPathOutputCacheGuard.AddPolicies);
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
    }

    /// <summary>
    /// The MCP endpoint is stateless: every request carries all it needs, so any replica or revision of the app can
    /// answer it. A stateful session lives in one process's memory, and a client whose next request reaches another
    /// replica (the app scales out under load) or a new revision (an update swaps them) gets "Session not found". The
    /// tools and resources here never call back into the client, so nothing is lost.
    /// </summary>
    internal static void AddEmbeddedMcpServer(IServiceCollection services) =>
        services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new() { Name = "ChurchBulletin", Version = "1.0.0" };
            })
            .WithHttpTransport(options => options.Stateless = true)
            .WithRequestFilters(filters => filters.AddCallToolFilter(FeatureDisabledToolFilter.Create))
            .WithTools<WorkOrderTools>()
            .WithTools<HistoryAuditTools>()
            .WithTools<EmployeeTools>()
            .WithTools<TeamTools>()
            .WithTools<VendorTools>()
            .WithResources<ReferenceResources>();
}
