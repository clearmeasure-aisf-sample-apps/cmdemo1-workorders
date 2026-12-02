using System.Reflection;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class VendorManagementGateTests
{
    [Test]
    public async Task Send_Should_DenyVendorDirectoryAndStillRunTeams_When_VendorManagementIsOff()
    {
        var handlers = PipelineHandlers.Create();
        var flags = new StubFeatureFlagEvaluator(vendorManagement: false, teamManagement: true);
        await using var provider = BuildPipeline(flags, handlers);
        var bus = new Bus(provider.GetRequiredService<IMediator>());

        var list = await Should.ThrowAsync<FeatureDisabledException>(() => bus.Send(new VendorsQuery()));
        list.FeatureName.ShouldBe(FeatureFlagNames.VendorManagement);
        list.RequestName.ShouldBe(nameof(VendorsQuery));

        var create = await Should.ThrowAsync<FeatureDisabledException>(() =>
            bus.Send(new CreateVendorCommand("Acme", "HVAC", null, null, null)));
        create.RequestName.ShouldBe(nameof(CreateVendorCommand));

        (await bus.Send(new TeamsQuery())).ShouldBeEmpty();
        (await bus.Send(new CreateTeamCommand("Crew", null, []))).Succeeded.ShouldBeTrue();

        handlers.Vendors.Calls.ShouldBe(0);
        handlers.CreateVendor.Calls.ShouldBe(0);
        handlers.Teams.Calls.ShouldBe(1);
        handlers.CreateTeam.Calls.ShouldBe(1);
    }

    [Test]
    public async Task Send_Should_RunVendorDirectory_When_VendorManagementIsOn()
    {
        var handlers = PipelineHandlers.Create();
        var flags = new StubFeatureFlagEvaluator(vendorManagement: true, teamManagement: false);
        await using var provider = BuildPipeline(flags, handlers);
        var bus = new Bus(provider.GetRequiredService<IMediator>());

        (await bus.Send(new VendorsQuery())).ShouldBeEmpty();
        (await bus.Send(new CreateVendorCommand("Acme", "HVAC", null, null, null))).Succeeded.ShouldBeTrue();
        handlers.Vendors.Calls.ShouldBe(1);
        handlers.CreateVendor.Calls.ShouldBe(1);
    }

    [TestCase(typeof(TeamsQuery))]
    [TestCase(typeof(EmployeeWorkLoadSummaryQuery))]
    [TestCase(typeof(CreateTeamCommand))]
    [TestCase(typeof(InProgressToWaitingOnVendorCommand))]
    [TestCase(typeof(WaitingOnVendorToInProgressCommand))]
    [TestCase(typeof(WaitingOnVendorToCancelledCommand))]
    public void Request_Should_NotRequireVendorManagement(Type requestType)
    {
        requestType.GetCustomAttributes<RequiresFeatureAttribute>(inherit: true)
            .Select(attribute => attribute.FeatureName)
            .ShouldNotContain(FeatureFlagNames.VendorManagement);
    }

    private static ServiceProvider BuildPipeline(
        StubFeatureFlagEvaluator flags,
        PipelineHandlers handlers)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<IBus>();
            cfg.AddOpenBehavior(typeof(FeatureFlagBehavior<,>));
        });
        services.AddSingleton<IFeatureFlagEvaluator>(flags);
        services.AddTransient<IRequestHandler<VendorsQuery, Vendor[]>>(_ => handlers.Vendors);
        services.AddTransient<IRequestHandler<CreateVendorCommand, CreateVendorResult>>(_ => handlers.CreateVendor);
        services.AddTransient<IRequestHandler<TeamsQuery, Team[]>>(_ => handlers.Teams);
        services.AddTransient<IRequestHandler<CreateTeamCommand, CreateTeamResult>>(_ => handlers.CreateTeam);
        return services.BuildServiceProvider();
    }

    private sealed record PipelineHandlers(
        CountingHandler<VendorsQuery, Vendor[]> Vendors,
        CountingHandler<CreateVendorCommand, CreateVendorResult> CreateVendor,
        CountingHandler<TeamsQuery, Team[]> Teams,
        CountingHandler<CreateTeamCommand, CreateTeamResult> CreateTeam)
    {
        public static PipelineHandlers Create() => new(
            new CountingHandler<VendorsQuery, Vendor[]>(_ => []),
            new CountingHandler<CreateVendorCommand, CreateVendorResult>(_ =>
                new CreateVendorResult(true, "created", Guid.NewGuid())),
            new CountingHandler<TeamsQuery, Team[]>(_ => []),
            new CountingHandler<CreateTeamCommand, CreateTeamResult>(_ =>
                new CreateTeamResult(true, "created", Guid.NewGuid())));
    }

    private sealed class CountingHandler<TRequest, TResponse>(Func<TRequest, TResponse> respond)
        : IRequestHandler<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public int Calls { get; private set; }

        public Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(respond(request));
        }
    }

    private sealed class StubFeatureFlagEvaluator(bool vendorManagement, bool teamManagement) : IFeatureFlagEvaluator
    {
        public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
            IsEnabledAsync(featureName, null, cancellationToken);

        public Task<bool> IsEnabledAsync(
            string featureName,
            string? userName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(featureName switch
            {
                FeatureFlagNames.VendorManagement => vendorManagement,
                FeatureFlagNames.TeamManagement => teamManagement,
                _ => false
            });
    }
}
