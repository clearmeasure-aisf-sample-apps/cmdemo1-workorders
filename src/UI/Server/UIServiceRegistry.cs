using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Validation;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.DataAccess;
using ClearMeasure.Bootcamp.DataAccess.FeatureFlags;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.DataAccess.Teeing;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Api;
using ClearMeasure.Bootcamp.UI.Server.Chaos;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using ClearMeasure.Bootcamp.UI.Shared;
using FluentValidation;
using Lamar;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using FunJeffreyCustomEventHealthCheck = ClearMeasure.Bootcamp.UI.Shared.FunJeffreyCustomEventHealthCheck;

namespace ClearMeasure.Bootcamp.UI.Server;

public class UiServiceRegistry : ServiceRegistry
{
    public UiServiceRegistry()
    {
        this.AddSingleton<IStartupFilter, TestingDatabaseStartupFilter>();
        this.AddValidatorsFromAssemblyContaining<WebServiceMessageValidator>(
            filter: result => !HttpEnvelopeValidationDeferral.IsDeferredValidator(result.ValidatorType));
        RegisterInProcessCreateCommandValidators();
        this.AddSingleton<Middleware.HttpEnvelopeValidatorSet>();
        this.AddScoped<DbContext, DataContext>();
        AddRealtimeBus();
        this.AddTransient<IWorkOrderNumberGenerator, WorkOrderNumberGenerator>();
        this.AddTransient<WorkOrderReformatAgent>();
        this.AddOptions<AutoReformatOptions>()
            .PostConfigure<IConfiguration>((options, configuration) =>
            {
                options.Disabled = AutoReformatAgentService.IsDisabled(configuration);
                var section = configuration.GetSection(AutoReformatOptions.SectionName);
                options.PollInterval = TimeSpan.FromSeconds(section.GetValue("PollIntervalSeconds", 5));
                options.ErrorRetryDelay = TimeSpan.FromSeconds(section.GetValue("ErrorRetryDelaySeconds", 30));
            })
            .ValidateOnStart();
        this.AddSingleton<IValidateOptions<AutoReformatOptions>, AutoReformatOptionsValidator>();
        this.AddHostedService<AutoReformatAgentService>();
        ScanForHandlersAndHealthChecks();
        this.AddScoped<DatabaseMigrationVersionReader>();
        AddHealthReporting();
    }

    /// <summary>
    /// In-process create shape rules (#1824). Builds each deferred FluentValidation type with
    /// <c>ActivatorUtilities</c> (same as <c>HttpEnvelopeValidatorSet</c>) and wraps it so the
    /// validator type is never an unkeyed DI service — Lamar would otherwise resolve it as
    /// <c>IValidator&lt;T&gt;</c> and <c>ValidationBehavior</c> would throw.
    /// </summary>
    private void RegisterInProcessCreateCommandValidators()
    {
        this.AddSingleton(sp => new CreateVendorCommandShapeRules(CreateDeferredValidator<CreateVendorCommandValidator>(sp)));
        this.AddSingleton(sp => new CreateTeamCommandShapeRules(CreateDeferredValidator<CreateTeamCommandValidator>(sp)));
        this.AddSingleton(sp => new CreateDatedWorkOrdersCommandShapeRules(
            CreateDeferredValidator<CreateDatedWorkOrdersCommandValidator>(sp)));
    }

    private static TValidator CreateDeferredValidator<TValidator>(IServiceProvider services)
        where TValidator : class =>
        (TValidator)ActivatorUtilities.CreateInstance(services, typeof(TValidator));

    /// <summary>MediatR with validation, feature-flag and chaos-fault behaviors, behind an <see cref="IBus"/> that also notifies realtime clients.</summary>
    private void AddRealtimeBus()
    {
        this.AddScoped<ChaosFaultState>();
        this.AddSingleton<RealtimeNotificationHub>();
        this.AddSingleton<IRealtimeNotificationHub>(sp => sp.GetRequiredService<RealtimeNotificationHub>());
        this.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<UiServiceRegistry>();
            cfg.RegisterServicesFromAssemblyContaining<HealthCheck>();
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(FeatureFlagBehavior<,>));
            cfg.AddOpenBehavior(typeof(ChaosFaultBehavior<,>));
            cfg.AddBehavior<IPipelineBehavior<WorkOrderCountByStatusQuery, Dictionary<string, int>>, StatusCountsTeeBehavior>();
        });
        this.AddTransient<WorkOrderCountByStatusCandidate>();
        this.AddHttpContextAccessor();
        this.AddSingleton<IFeatureFlagUserAccessor, HttpRequestFeatureFlagUser>();
        this.AddSingleton<IFeatureFlagEvaluator, RuntimeFeatureFlagEvaluator>();
        this.AddTransient<IBus>(provider => new ServerRealtimeBus(
            provider.GetRequiredService<IMediator>(),
            provider.GetRequiredService<IRealtimeNotificationHub>(),
            provider.GetRequiredService<IFeatureFlagEvaluator>()));
    }

    private void ScanForHandlersAndHealthChecks() =>
        Scan(scanner =>
        {
            scanner.WithDefaultConventions();
            scanner.AssemblyContainingType<CanConnectToDatabaseHealthCheck>();
            scanner.AssemblyContainingType<HealthCheck>();
            scanner.AssemblyContainingType<Is64BitProcessHealthCheck>();
            scanner.AssemblyContainingType<CanConnectToLlmServerHealthCheck>();
            scanner.AssemblyContainingType<FunJeffreyCustomEventHealthCheck>();
            scanner.AssemblyContainingType<ToolProvider>();
            scanner.ConnectImplementationsToTypesClosing(typeof(IRequestHandler<,>));
            scanner.ConnectImplementationsToTypesClosing(typeof(INotificationHandler<>));
        });

    private void AddHealthReporting()
    {
        this.AddHealthChecks()
            .AddCheck<CanConnectToLlmServerHealthCheck>("LlmGateway")
            .AddCheck<CanConnectToDatabaseHealthCheck>("DataAccess")
            .AddCheck<Is64BitProcessHealthCheck>("Server")
            .AddCheck<HealthCheck>("API")
            .AddCheck<FunJeffreyCustomEventHealthCheck>("Jeffrey")
            .AddCheck<NeedsRebootHealthCheck>("NeedsReboot")
            .AddCheck<ProcessThreadCountHealthCheck>("ProcessThreadCount");
        this.AddSingleton<ILlmHealthCheckCache>(_ => new LlmHealthCheckCache());
        this.AddSingleton<IDetailedHealthReportProvider, DetailedHealthReportProvider>();
        this.AddSingleton<IHttpRequestMetricsCounter, HttpRequestMetricsCounter>();
    }
}
