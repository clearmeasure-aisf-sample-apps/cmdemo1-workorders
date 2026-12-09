using System.Reflection;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Server.BuildFacts;
using ClearMeasure.Bootcamp.UI.Server.Chaos;
using ClearMeasure.Bootcamp.UI.Server.Grpc;
using ClearMeasure.Bootcamp.UI.Server.LiveTelemetry;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using ClearMeasure.Bootcamp.UI.Server.Rum;
using ClearMeasure.Bootcamp.UI.Server.RateLimiting;
using ClearMeasure.Bootcamp.UI.Server.Testing;
using ClearMeasure.Bootcamp.UI.Server.TestSupport;
using ChurchBulletin.ServiceDefaults;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.StaticFiles;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// The UI.Server request pipeline, in order: observability, error handling, transport and static files, the guards
/// in front of the API, request processing, then the endpoints. Middleware order matters; keep each step's position.
/// </summary>
public static class ServerPipeline
{
    public static void UseServerPipeline(this WebApplication app)
    {
        app.UseSerilogShutdown();
        app.MapDefaultEndpoints();
        UseObservability(app);
        UseErrorHandling(app);
        UseTransportAndStaticFiles(app);
        UseApiGuards(app);
        UseRequestProcessing(app);
        MapApplicationEndpoints(app);
        MapOperationalEndpoints(app);
    }

    private static void UseObservability(WebApplication app)
    {
        app.UseMiddleware<HttpRequestMetricsMiddleware>();
        app.UseMiddleware<LiveTelemetryMiddleware>();
        app.UseCorrelationId();
    }

    private static void UseErrorHandling(WebApplication app)
    {
        app.UseWhen(
            context => ApiRoutePolicy.IsMachineClientPath(context.Request.Path),
            branch => branch.UseExceptionHandler(new ExceptionHandlerOptions
            {
                ExceptionHandler = context => ProblemDetailsExceptionHandler.HandleAsync(context, app.Environment)
            }));

        if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }
    }

    private static void UseTransportAndStaticFiles(WebApplication app)
    {
        ForwardedClientAddress.Use(app);
        app.UseMiddleware<SecurityHeadersMiddleware>();
        if (!app.Environment.IsEnvironment("Testing"))
        {
            app.UseHttpsRedirection();
        }

        app.UseRequestDecompression();
        app.UseResponseCompression();
        app.UseStaticFiles(BuildUnoStaticFileOptions());
        app.UseRouting();
    }

    private static StaticFileOptions BuildUnoStaticFileOptions()
    {
        var provider = new FileExtensionContentTypeProvider();
        provider.Mappings[".wasm"] = "application/wasm";
        provider.Mappings[".clr"] = "application/octet-stream";
        provider.Mappings[".dat"] = "application/octet-stream";
        provider.Mappings[".pdb"] = "application/octet-stream";
        provider.Mappings[".blat"] = "application/octet-stream";
        provider.Mappings[".icu"] = "application/octet-stream";
        provider.Mappings[".dll"] = "application/octet-stream";
        provider.Mappings[".mjs"] = "application/javascript";
        provider.Mappings[".json"] = "application/json";
        provider.Mappings[".woff"] = "font/woff";
        provider.Mappings[".woff2"] = "font/woff2";
        provider.Mappings[".ttf"] = "font/ttf";
        return new StaticFileOptions
        {
            ContentTypeProvider = provider,
            OnPrepareResponse = ApplyImmutableCacheHeaders
        };
    }

    private static void ApplyImmutableCacheHeaders(StaticFileResponseContext context)
    {
        var path = context.Context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/package_", StringComparison.Ordinal)
            || path.StartsWith("/_framework/", StringComparison.Ordinal))
        {
            context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }

    private static void UseApiGuards(WebApplication app)
    {
        app.UseWhen(
            context => ApiRoutePolicy.IsRateLimitedPath(context.Request.Path),
            branch => branch.UseRequestTimeouts());
        app.UseMiddleware<ChaosFaultInjectionMiddleware>();
        app.UseMiddleware<ApiKeyAuthenticationMiddleware>();
        app.UseMiddleware<DiagnosticEndpointAccessMiddleware>();
        app.UseMiddleware<DetailedHealthAuthMiddleware>();
        app.UseTestSupport();
        app.UseMachineClientStatusCodeProblemDetails();
        if (app.Services.IsServerCorsActive())
        {
            app.UseCors(ServerCorsOptions.PolicyName);
        }
    }

    private static void UseRequestProcessing(WebApplication app)
    {
        app.UseWebSockets();
        app.UseMiddleware<RealtimeNotificationWebSocketMiddleware>();
        app.UseMcpFeatureGate();
        app.MapTestingEndpoints();
        // Spend the rate-limit permit before the body is buffered or validated, so a flood of malformed
        // single-API posts is limited too (#2071).
        app.UseMiddleware<RateLimitingMiddleware>();
        app.UseMiddleware<RequestBodySizeMiddleware>();
        app.UseRequestBodyBuffering();
        app.UseMiddleware<IdempotencyMiddleware>();
        app.UseMiddleware<WebServiceMessageValidationMiddleware>();
        app.UseMiddleware<LlmRequestThrottleMiddleware>();
        app.UseOutputCache();
    }

    private static void MapApplicationEndpoints(WebApplication app)
    {
        app.MapRazorPages();
        var apiControllers = app.MapControllers();
        ApiControllerMapping.ApplyRequestTimeout(app, apiControllers);
        ApiControllerMapping.ApplyCorsWhenActive(app, apiControllers);
        app.MapTestSupport();
        app.MapGrpcService<WorkOrdersGrpcService>();
        app.MapMcp("/mcp");
        app.MapFallback(FallbackToIndexHtml);
    }

    /// <summary>Reboot demo switch, version, live telemetry, build facts and health checks.</summary>
    private static void MapOperationalEndpoints(WebApplication app)
    {
        app.MapGet("/_demo/setneedsreboot/{value:bool}", (bool value) =>
        {
            NeedsRebootHealthCheck.NeedsReboot = value;
            return Results.Text($"NeedsReboot set to {value}");
        });
        app.MapGet("/_version", () => Results.Json(new { version = InformationalVersion() }))
            .CacheOutput(OutputCachePolicyNames.VersionMetadata);
        app.MapLiveTelemetry();
        app.MapBuildFacts();
        app.MapRumEndpoint();
        app.MapHealthChecks("_healthcheck", new HealthCheckOptions
        {
            ResponseWriter = HealthCheckPlainTextResponseWriter.WriteAsync
        }).CacheOutput(OutputCachePolicyNames.SimpleHealth);
        app.MapHealthChecks("_healthcheck/detailed", new HealthCheckOptions
        {
            ResponseWriter = DetailedHealthCheckResponseWriter.WriteAsync
        });
    }

    private static string? InformationalVersion() =>
        typeof(ServerPipeline).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    internal static async Task FallbackToIndexHtml(HttpContext context)
    {
        if (ApiRoutePolicy.IsMachineClientPath(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var env = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var fileInfo = env.WebRootFileProvider.GetFileInfo("index.html");
        if (!fileInfo.Exists)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await using var stream = fileInfo.CreateReadStream();
        await stream.CopyToAsync(context.Response.Body);
    }
}
