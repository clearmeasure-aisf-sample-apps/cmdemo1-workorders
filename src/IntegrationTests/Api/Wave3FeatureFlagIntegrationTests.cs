using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Client;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Lamar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.JSInterop;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class Wave3FeatureFlagIntegrationTests
{
    [Test]
    public async Task SingleApi_Should_Return403Problem_When_AiAssistantIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.AiAssistant, enabled: false);

        using var response = await factory.PostSingleApiAsync(new ApplicationChatQuery("hello", "tlovejoy"));

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, FeatureFlagNames.AiAssistant);
    }

    [TestCase(FeatureFlagNames.WorkOrderChat, FeatureFlagNames.WorkOrderChat)]
    [TestCase(FeatureFlagNames.AiAssistant, FeatureFlagNames.AiAssistant)]
    public async Task WorkOrderChatQuery_Should_BeDenied_When_FlagOrParentIsOff(
        string disabledFlag,
        string expectedFeature)
    {
        var order = WorkOrderBuilder.Create().WithNumber("WO-930").Build();
        await using var factory = new FeatureFlagTestFactory(disabledFlag, enabled: false);
        using var scope = factory.Services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var ex = await Should.ThrowAsync<FeatureDisabledException>(() =>
            bus.Send(new WorkOrderChatQuery("status?", order)));

        ex.FeatureName.ShouldBe(expectedFeature);
    }

    [TestCase(FeatureFlagNames.WorkOrderAutoReformat, FeatureFlagNames.WorkOrderAutoReformat)]
    [TestCase(FeatureFlagNames.AiAssistant, FeatureFlagNames.AiAssistant)]
    public async Task ReformatWorkOrderCommand_Should_BeDenied_When_FlagOrParentIsOff(
        string disabledFlag,
        string expectedFeature)
    {
        await using var factory = new FeatureFlagTestFactory(disabledFlag, enabled: false);
        using var scope = factory.Services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var ex = await Should.ThrowAsync<FeatureDisabledException>(() =>
            bus.Send(new ReformatWorkOrderCommand("WO-931", "Title", "Desc")));

        ex.FeatureName.ShouldBe(expectedFeature);
    }

    [TestCase(FeatureFlagNames.AiTranslation)]
    [TestCase(FeatureFlagNames.AiAssistant)]
    public async Task TranslationService_InServerDi_Should_ReturnOriginal_When_FlagOrParentIsOff(string disabledFlag)
    {
        await using var factory = new FeatureFlagTestFactory(disabledFlag, enabled: false);
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ITranslationService>();

        var result = await service.TranslateAsync("Leaky pipe", "es-ES");

        result.ShouldBe("Leaky pipe");
    }

    [Test]
    public void ClientServiceRegistry_Should_ResolveTranslationServiceWithFeatureEvaluator()
    {
        using var container = ClientContainer();

        container.GetInstance<IFeatureFlagEvaluator>().ShouldNotBeNull();
        container.GetInstance<ITranslationService>().ShouldBeOfType<TranslationService>();
    }

    [Test]
    public void ClientServiceRegistry_Should_ResolveTheRemotableBusAndItsPublisherGateway()
    {
        using var container = ClientContainer();

        container.GetInstance<IPublisherGateway>().ShouldBeOfType<PublisherGateway>();
        container.GetInstance<IBus>().ShouldBeOfType<RemotableBus>();
    }

    private static Container ClientContainer() =>
        new(registry =>
        {
            registry.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            registry.AddSingleton(new HttpClient { BaseAddress = new Uri("https://localhost") });
            registry.AddSingleton<IHostEnvironment>(new StubHostEnvironment());
            registry.AddSingleton<IJSRuntime>(new StubJsRuntime());
            registry.AddLogging();
            registry.IncludeRegistry<UIClientServiceRegistry>();
        });

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "Client";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class StubJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            ValueTask.FromResult(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args) =>
            ValueTask.FromResult(default(TValue)!);
    }
}
