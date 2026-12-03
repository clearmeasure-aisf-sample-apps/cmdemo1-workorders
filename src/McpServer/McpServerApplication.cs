using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.McpServer.Resources;
using ClearMeasure.Bootcamp.McpServer.Tools;
using Lamar.Microsoft.DependencyInjection;
using ChurchBulletin.ServiceDefaults;
using Microsoft.AspNetCore.Mvc;

namespace ClearMeasure.Bootcamp.McpServer;

/// <summary>
/// Host bootstrap for standalone MCP server startup.
/// </summary>
public static class McpServerApplication
{
    private static readonly JsonSerializerOptions ProblemJsonOptions = new(JsonSerializerDefaults.Web);
    /// <summary>
    /// Determines whether the MCP server should use HTTP transport.
    /// </summary>
    public static bool ShouldUseHttpTransport(string[] args, IConfiguration configuration) =>
        args.Contains("--http") ||
        string.Equals(configuration["Transport"], "http", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Builds and runs the MCP server host.
    /// </summary>
    public static async Task RunAsync(string[] args)
    {
        var app = BuildApplication(args);
        await app.RunAsync();
    }

    internal static WebApplication BuildApplication(string[] args, Action<WebApplicationBuilder>? configureBuilder = null)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddSerilogJsonConsole();

        builder.Host.UseLamar(registry => { registry.IncludeRegistry<McpServiceRegistry>(); });

        var mcpBuilder = AddMcpServerWithTools(builder.Services);

        configureBuilder?.Invoke(builder);

        var useHttp = ShouldUseHttpTransport(args, builder.Configuration);
        ConfigureTransport(mcpBuilder, useHttp);

        var app = builder.Build();

        app.UseSerilogShutdown();
        ConfigurePipeline(app, useHttp);

        return app;
    }

    private static IMcpServerBuilder AddMcpServerWithTools(IServiceCollection services) =>
        services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new()
                {
                    Name = "ChurchBulletin",
                    Version = "1.0.0"
                };
            })
            .WithRequestFilters(filters => filters.AddCallToolFilter(FeatureDisabledToolFilter.Create))
            .WithTools<WorkOrderTools>()
            .WithTools<HistoryAuditTools>()
            .WithTools<EmployeeTools>()
            .WithTools<TeamTools>()
            .WithTools<VendorTools>()
            .WithResources<ReferenceResources>();

    private static void ConfigureTransport(IMcpServerBuilder mcpBuilder, bool useHttp)
    {
        if (useHttp)
        {
            mcpBuilder.WithHttpTransport();
        }
        else
        {
            mcpBuilder.WithStdioServerTransport();
        }
    }

    private static void ConfigurePipeline(WebApplication app, bool useHttp)
    {
        if (useHttp)
        {
            app.UseCorrelationId();
            app.UseMcpFeatureGate();
            app.MapMcp("/mcp");
        }
    }

    /// <summary>Gates <c>/mcp</c> HTTP endpoints behind <see cref="FeatureFlagNames.McpServer"/>.</summary>
    public static void UseMcpFeatureGate(this IApplicationBuilder app) =>
        app.Use((context, next) => IsMcpRequest(context.Request.Path) ? GateMcpRequestAsync(context, next) : next());

    private static bool IsMcpRequest(PathString path) =>
        path.StartsWithSegments("/mcp", StringComparison.OrdinalIgnoreCase);

    private static async Task GateMcpRequestAsync(HttpContext context, Func<Task> next)
    {
        if (!await IsMcpEnabledAsync(context))
        {
            await WriteFeatureDisabledProblemAsync(context, FeatureFlagNames.McpServer);
            return;
        }

        await next();
    }

    private static Task<bool> IsMcpEnabledAsync(HttpContext context) =>
        IsMcpEvaluatorEnabledAsync(
            context.RequestServices.GetService<IFeatureFlagEvaluator>(),
            context.RequestAborted);

    private static Task<bool> IsMcpEvaluatorEnabledAsync(
        IFeatureFlagEvaluator? evaluator,
        CancellationToken cancellationToken) =>
        evaluator is null
            ? Task.FromResult(true)
            : evaluator.IsEnabledAsync(FeatureFlagNames.McpServer, cancellationToken);

    /// <summary>Writes HTTP 403 <c>application/problem+json</c> naming the disabled feature.</summary>
    public static Task WriteFeatureDisabledProblemAsync(HttpContext context, string featureName)
    {
        var problem = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
            Title = "Feature disabled",
            Status = StatusCodes.Status403Forbidden,
            Detail = $"The {featureName} feature is disabled, so this endpoint cannot run.",
            Instance = context.Request.Path,
            Extensions = { ["feature"] = featureName }
        };

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsync(
            JsonSerializer.Serialize(problem, ProblemJsonOptions),
            context.RequestAborted);
    }
}
