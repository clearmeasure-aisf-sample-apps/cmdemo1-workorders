using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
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
}
