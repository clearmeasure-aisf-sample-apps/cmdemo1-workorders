using System.Reflection;
using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Shell;
using ClearMeasure.Bootcamp.UnitTests.Worker;
using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Palermo.BlazorMvc;
using Shouldly;
using Worker.Sagas.AiBotWorkerOrder;
using Worker.Sagas.AiBotWorkerOrder.Commands;
using ReformatResult = ClearMeasure.Bootcamp.UI.Server.WorkOrderReformatAgent.ReformatResult;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class Wave3FeatureFlagsTests
{
    private static readonly PropertyInfo SagaCompletedProperty =
        typeof(NServiceBus.Saga).GetProperty("Completed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
        ?? throw new InvalidOperationException("Saga.Completed property not found.");

    [TestCase(FeatureFlagNames.AiAssistant)]
    [TestCase(FeatureFlagNames.WorkOrderChat)]
    [TestCase(FeatureFlagNames.WorkOrderAutoReformat)]
    [TestCase(FeatureFlagNames.AiBotWorker)]
    [TestCase(FeatureFlagNames.AiTranslation)]
    public void NewWave3Flags_Should_DefaultToEnabled(string key)
    {
        FeatureFlagCatalog.GetDefault(key).ShouldBeTrue();
    }

    [TestCase(FeatureFlagNames.WorkOrderChat)]
    [TestCase(FeatureFlagNames.WorkOrderAutoReformat)]
    [TestCase(FeatureFlagNames.AiBotWorker)]
    [TestCase(FeatureFlagNames.AiTranslation)]
    public async Task ChildAiFlags_Should_EvaluateFalse_When_AiAssistantParentIsOff(string childKey)
    {
        var stub = new StubFeatureFlags()
            .With(FeatureFlagNames.AiAssistant, false)
            .With(childKey, true);

        (await stub.IsEnabledAsync(childKey)).ShouldBeFalse();
        FeatureFlagCatalog.GetAllRequiredFlags(childKey).ShouldBe([FeatureFlagNames.AiAssistant, childKey]);
    }

    [Test]
    public async Task NavMenu_MainLayout_And_Footer_Should_HideAiLinks_When_AiAssistantIsOff()
    {
        var flags = new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, false);
        await using var navCtx = FeatureFlagTestContext.CreateNavContext(flags);
        await using var shellCtx = ShellLayoutContext.Create(authenticateAsUser: "hsimpson", featureFlags: flags);

        var menu = navCtx.Render<NavMenu>();
        var layout = shellCtx.Render<CascadingAuthenticationState>(p => p.AddChildContent<MainLayout>());

        menu.FindAll($"[data-testid='{NavMenu.Elements.AiAgent}']").ShouldBeEmpty();
        layout.FindAll($"[data-testid='{nameof(MainLayout.Elements.HelpLink)}']").ShouldBeEmpty();
        layout.FindAll($"[data-testid='{nameof(MainLayout.Elements.FooterHelpLink)}']").ShouldBeEmpty();
    }

    [Test]
    public async Task NavMenu_MainLayout_And_Footer_Should_ShowAiLinks_When_AiAssistantIsOn()
    {
        var flags = new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, true);
        await using var navCtx = FeatureFlagTestContext.CreateNavContext(flags);
        await using var shellCtx = ShellLayoutContext.Create(authenticateAsUser: "hsimpson", featureFlags: flags);

        var menu = navCtx.Render<NavMenu>();
        var layout = shellCtx.Render<CascadingAuthenticationState>(p => p.AddChildContent<MainLayout>());

        menu.Find($"[data-testid='{NavMenu.Elements.AiAgent}']").ShouldNotBeNull();
        layout.Find($"[data-testid='{nameof(MainLayout.Elements.HelpLink)}']").ShouldNotBeNull();
        layout.Find($"[data-testid='{nameof(MainLayout.Elements.FooterHelpLink)}']").ShouldNotBeNull();
    }

    [Test]
    public async Task ApplicationChat_Should_ShowUnavailableAndSkipQuery_When_AiAssistantIsOff()
    {
        var bus = FeatureFlagTestContext.CreateCountingBus();
        await using var ctx = CreateChatPageContext(bus, new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, false));

        var component = ctx.Render<ApplicationChat>();

        component.Find("[data-testid='ai-agent-unavailable']").TextContent.ShouldContain("AI Assistant is unavailable");
        component.FindAll($"[data-testid='{ApplicationChat.Elements.ChatInput}']").ShouldBeEmpty();
        bus.SentTypes.ShouldBeEmpty();
    }

    [Test]
    public async Task ApplicationChat_Should_ShowChatContainer_When_AiAssistantIsOn()
    {
        var bus = FeatureFlagTestContext.CreateCountingBus();
        await using var ctx = CreateChatPageContext(bus, new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, true));

        var component = ctx.Render<ApplicationChat>();

        component.Find($"[data-testid='{ApplicationChat.Elements.ChatContainer}']").ShouldNotBeNull();
        component.Find($"[data-testid='{ApplicationChat.Elements.ChatInput}']").ShouldNotBeNull();
    }

    [TestCase(FeatureFlagNames.WorkOrderChat, false)]
    [TestCase(FeatureFlagNames.AiAssistant, false)]
    public async Task WorkOrderChat_Should_HidePanel_When_FlagOrParentIsOff(string disabledKey, bool enabled)
    {
        var user = EmployeeBuilder.Create("jpalermo").WithRole("Creator", true, true).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-911").WithTitle("HVAC")
            .CreatedBy(user).AssignedTo(user).Build();
        var flags = new StubFeatureFlags().With(disabledKey, enabled);
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).Editing(order).WithFeatureFlags(flags);
        await using var ctx = page.Build();

        var manage = page.Render(ctx);
        var chat = ctx.Render<WorkOrderChat>();
        await chat.InvokeAsync(() => chat.Instance.Handle(new WorkOrderSelectedEvent(order)));

        manage.FindComponents<WorkOrderChat>().ShouldBeEmpty();
        chat.FindAll($"[data-testid='{nameof(WorkOrderChat.Elements.WorkOrderChatTooltip)}']").ShouldBeEmpty();
    }

    [Test]
    public async Task WorkOrderChat_Should_RenderPanel_When_FlagsAreOn()
    {
        var user = EmployeeBuilder.Create("jpalermo").WithRole("Creator", true, true).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-912").WithTitle("HVAC")
            .CreatedBy(user).AssignedTo(user).Build();
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).Editing(order)
            .WithFeatureFlags(new StubFeatureFlags());
        await using var ctx = page.Build();

        var manage = page.Render(ctx);
        var chat = manage.FindComponent<WorkOrderChat>();
        await chat.InvokeAsync(() => chat.Instance.Handle(new WorkOrderSelectedEvent(order)));

        chat.Find($"[data-testid='{nameof(WorkOrderChat.Elements.WorkOrderChatTooltip)}']").ShouldNotBeNull();
    }

    [TestCase(FeatureFlagNames.AiTranslation, false)]
    [TestCase(FeatureFlagNames.AiAssistant, false)]
    public async Task TranslationService_Should_SkipLlmAndReturnOriginal_When_FlagOrParentIsOff(
        string disabledKey,
        bool value)
    {
        var factory = new CountingChatClientFactory();
        var evaluator = new StubEvaluator { [disabledKey] = value };
        var service = new TranslationService(factory, evaluator);

        var translated = await service.TranslateAsync("Check valve", "es-ES");

        translated.ShouldBe("Check valve");
        factory.Calls.ShouldBe(0);
    }

    [Test]
    public async Task TranslationService_Should_TranslateViaLlm_When_BothAiFlagsAreOn()
    {
        var factory = new CountingChatClientFactory();
        var evaluator = new StubEvaluator();
        var service = new TranslationService(factory, evaluator);

        var translated = await service.TranslateAsync("Check valve", "es-ES");

        translated.ShouldBe("translated");
        factory.Calls.ShouldBe(1);
    }

    [TestCase(FeatureFlagNames.WorkOrderAutoReformat, false)]
    [TestCase(FeatureFlagNames.AiAssistant, false)]
    public async Task AutoReformatAgentService_Should_SkipDraftQuery_When_FlagOrParentIsOff(
        string disabledKey,
        bool value)
    {
        var bus = FeatureFlagTestContext.CreateCountingBus();
        var evaluator = new StubEvaluator { [disabledKey] = value };
        var service = CreateReformatService(bus, evaluator);

        await service.ReformatWorkOrdersAsync();

        bus.SentTypes.ShouldBeEmpty();
    }

    [Test]
    public async Task AutoReformatAgentService_Should_QueryAndReformatDrafts_When_BothAiFlagsAreOn()
    {
        var draft = WorkOrderBuilder.Create().WithNumber("WO-915").WithStatus(WorkOrderStatus.Draft).Build();
        var bus = new ReformatStubBus(draft);
        var evaluator = new StubEvaluator();
        var service = CreateReformatService(bus, evaluator);

        await service.ReformatWorkOrdersAsync();

        bus.Reformatted.ShouldBe(["WO-915"]);
    }

    [TestCase(FeatureFlagNames.AiBotWorker, false)]
    [TestCase(FeatureFlagNames.AiAssistant, false)]
    public async Task AiBotWorkOrderSaga_Should_MarkCompleteWithoutTransitioning_When_FlagOrParentIsOff(
        string disabledKey,
        bool value)
    {
        var map = FeatureFlagCatalog.All.ToDictionary(k => k, FeatureFlagCatalog.GetDefault, StringComparer.Ordinal);
        map[disabledKey] = value;
        var bus = new SagaStubBus(map);
        var saga = new AiBotWorkOrderSaga(bus, new CountingChatClientFactory(), logger: NullLogger<AiBotWorkOrderSaga>.Instance) { Data = new AiBotWorkOrderSagaState() };
        var stub = StubMessageHandlerContext.Create();

        await saga.Handle(new StartAiBotWorkOrderSagaCommand(Guid.NewGuid(), "WO-920"), stub.Context);

        ((bool)SagaCompletedProperty.GetValue(saga)!).ShouldBeTrue();
        bus.WorkOrderQueriesSent.ShouldBe(0);
        stub.PublishedMessages.ShouldBeEmpty();
    }

    private static AutoReformatAgentService CreateReformatService(IBus bus, IFeatureFlagEvaluator evaluator)
    {
        var services = new ServiceCollection();
        services.AddSingleton(bus);
        services.AddSingleton(evaluator);
        services.AddSingleton<WorkOrderReformatAgent>(new StubReformatAgent());
        var provider = services.BuildServiceProvider();
        return new AutoReformatAgentService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLoggerFactory.Instance,
            Options.Create(new AutoReformatOptions()),
            TimeProvider.System);
    }

    private static BunitContext CreateChatPageContext(IBus bus, IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.Services.AddLogging();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(userName: "hsimpson"));
        ctx.Services.AddSingleton(flags);
        return ctx;
    }

    private sealed class StubEvaluator : Dictionary<string, bool>, IFeatureFlagEvaluator
    {
        public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
            IsEnabledAsync(featureName, null, cancellationToken);

        public Task<bool> IsEnabledAsync(
            string featureName,
            string? userName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(TryGetValue(featureName, out var enabled) ? enabled : FeatureFlagCatalog.GetDefault(featureName));
    }

    private sealed class CountingChatClientFactory() : ChatClientFactory(null!)
    {
        public int Calls { get; private set; }

        public override Task<IChatClient> GetChatClient()
        {
            Calls++;
            return Task.FromResult<IChatClient>(new StubReplyClient());
        }
    }

    private sealed class StubReplyClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse([new ChatMessage(ChatRole.Assistant, "translated")]));

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class StubReformatAgent()
        : WorkOrderReformatAgent(new CountingChatClientFactory(), NullLogger<WorkOrderReformatAgent>.Instance)
    {
        public override Task<ReformatResult?> ReformatWorkOrderAsync(WorkOrder workOrder) =>
            Task.FromResult<ReformatResult?>(new ReformatResult("Updated", "Updated description."));
    }

    private sealed class ReformatStubBus(WorkOrder order) : Bus(null!)
    {
        public List<string> Reformatted { get; } = [];

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderSpecificationQuery)
            {
                return Task.FromResult((TResponse)(object)new[] { order });
            }

            if (request is ReformatWorkOrderCommand command)
            {
                Reformatted.Add(command.Number);
                return Task.FromResult((TResponse)(object)order);
            }

            throw new NotSupportedException(request.GetType().Name);
        }
    }

    private sealed class SagaStubBus(IReadOnlyDictionary<string, bool> flags) : IBus
    {
        public int WorkOrderQueriesSent { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is FeatureFlagsQuery)
            {
                return Task.FromResult((TResponse)(object)new FeatureFlagsResult(flags));
            }

            WorkOrderQueriesSent++;
            return Task.FromResult(default(TResponse)!);
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}
