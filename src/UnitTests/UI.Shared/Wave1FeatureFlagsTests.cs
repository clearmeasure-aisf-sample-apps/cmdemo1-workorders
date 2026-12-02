using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderSearch;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Shell;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class Wave1FeatureFlagsTests
{
    [TestCase(FeatureFlagNames.DarkMode)]
    [TestCase(FeatureFlagNames.BoardView)]
    [TestCase(FeatureFlagNames.WorkOrderPrint)]
    [TestCase(FeatureFlagNames.StatusHistory)]
    [TestCase(FeatureFlagNames.SlaHealthCard)]
    [TestCase(FeatureFlagNames.Reports)]
    [TestCase(FeatureFlagNames.NotificationsPanel)]
    [TestCase(FeatureFlagNames.GlobalSearch)]
    public void NewWave1Flags_Should_DefaultToEnabled(string key)
    {
        FeatureFlagCatalog.GetDefault(key).ShouldBeTrue();
    }

    [Test]
    public async Task MainLayout_Should_HideDarkModeNotificationsAndGlobalSearch_When_FlagsAreOff()
    {
        var flags = new StubFeatureFlags()
            .With(FeatureFlagNames.DarkMode, false)
            .With(FeatureFlagNames.NotificationsPanel, false)
            .With(FeatureFlagNames.GlobalSearch, false);
        var bus = new CountingBus();
        await using var ctx = ShellLayoutContext.Create(bus: bus, authenticateAsUser: "hsimpson", featureFlags: flags);

        var layout = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<MainLayout>());

        layout.FindAll($"[data-testid='{nameof(MainLayout.Elements.DarkModeToggle)}']").ShouldBeEmpty();
        layout.FindAll($"[data-testid='{nameof(MainLayout.Elements.NotificationsButton)}']").ShouldBeEmpty();
        layout.FindAll("[role='search']").ShouldBeEmpty();
        bus.SentTypes.ShouldNotContain(typeof(NotificationsPanelQuery));
    }

    [Test]
    public async Task MainLayout_Should_ShowDarkModeNotificationsAndGlobalSearch_When_FlagsAreOn()
    {
        var bus = new CountingBus();
        await using var ctx = ShellLayoutContext.Create(bus: bus, authenticateAsUser: "hsimpson", featureFlags: new StubFeatureFlags());

        var layout = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<MainLayout>());

        layout.Find($"[data-testid='{nameof(MainLayout.Elements.DarkModeToggle)}']").ShouldNotBeNull();
        layout.Find($"[data-testid='{nameof(MainLayout.Elements.NotificationsButton)}']").ShouldNotBeNull();
        layout.Find("[role='search']").ShouldNotBeNull();
        bus.SentTypes.ShouldContain(typeof(NotificationsPanelQuery));
    }

    [Test]
    public async Task NavMenu_Should_HideReportsAndSlaCard_When_FlagsAreOff()
    {
        var flags = new StubFeatureFlags()
            .With(FeatureFlagNames.Reports, false)
            .With(FeatureFlagNames.SlaHealthCard, false);
        await using var ctx = CreateNavContext(flags);

        var menu = ctx.Render<NavMenu>();

        menu.FindAll($"[data-testid='{NavMenu.Elements.Reports}']").ShouldBeEmpty();
        menu.FindAll($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']").ShouldBeEmpty();
    }

    [Test]
    public async Task NavMenu_Should_ShowReportsAndSlaCard_When_FlagsAreOn()
    {
        await using var ctx = CreateNavContext(new StubFeatureFlags());

        var menu = ctx.Render<NavMenu>();

        menu.Find($"[data-testid='{NavMenu.Elements.Reports}']").ShouldNotBeNull();
        menu.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']").ShouldNotBeNull();
    }

    [Test]
    public async Task Reports_Should_ShowUnavailableAndSkipQuery_When_ReportsFlagIsOff()
    {
        var bus = new CountingBus();
        await using var ctx = CreateAuthContext(bus, new StubFeatureFlags().With(FeatureFlagNames.Reports, false));

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Reports>());

        component.Find("[data-testid='reports-unavailable']").TextContent.ShouldContain("Reports is unavailable");
        component.FindAll($"[data-testid='{Reports.Elements.ExportButton}']").ShouldBeEmpty();
        bus.SentTypes.ShouldNotContain(typeof(WorkOrderReportsQuery));
    }

    [Test]
    public async Task Settings_Should_ShowUnavailableAndHideSwitch_When_DarkModeFlagIsOff()
    {
        await using var ctx = CreateSettingsContext(new StubFeatureFlags().With(FeatureFlagNames.DarkMode, false));

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Settings>());

        component.Find("[data-testid='dark-mode-unavailable']").TextContent.ShouldContain("Dark mode is unavailable");
        component.FindAll($"[data-testid='{nameof(Settings.Elements.DarkModeSwitch)}']").ShouldBeEmpty();
    }

    [Test]
    public async Task WorkOrderSearch_Should_HideBoardSwitchAndForceTable_When_BoardViewFlagIsOff()
    {
        await using var ctx = WorkOrderSearchPageBuilder.Create()
            .WithFeatureFlags(new StubFeatureFlags().With(FeatureFlagNames.BoardView, false))
            .Build();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("workorder/search?View=Board");

        var component = ctx.Render<WorkOrderSearch>();

        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.BoardViewButton}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.BoardView}']").ShouldBeEmpty();
        component.FindAll("table.grid-data").Count.ShouldBe(1);
    }

    [Test]
    public async Task WorkOrderSearch_Should_ShowBoardSwitchAndRenderBoard_When_BoardViewFlagIsOn()
    {
        await using var ctx = WorkOrderSearchPageBuilder.Create()
            .WithFeatureFlags(new StubFeatureFlags())
            .Build();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("workorder/search?View=Board");

        var component = ctx.Render<WorkOrderSearch>();

        component.Find($"[data-testid='{WorkOrderSearch.Elements.BoardViewButton}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderSearch.Elements.BoardView}']").ShouldNotBeNull();
    }

    [Test]
    public async Task WorkOrderManage_Should_HidePrintAndStatusHistory_When_FlagsAreOff()
    {
        var user = EmployeeBuilder.Create("jpalermo").WithRole("Creator", true, false).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-901").WithTitle("Door").CreatedBy(user).Build();
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .Editing(order)
            .WithFeatureFlags(new StubFeatureFlags()
                .With(FeatureFlagNames.WorkOrderPrint, false)
                .With(FeatureFlagNames.StatusHistory, false));
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.FindAll($"[data-testid='{WorkOrderManage.Elements.PrintLink}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.StatusHistory}']").ShouldBeEmpty();
    }

    [Test]
    public async Task WorkOrderManage_Should_ShowPrintAndStatusHistory_When_FlagsAreOn()
    {
        var user = EmployeeBuilder.Create("jpalermo").WithRole("Creator", true, false).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-902").WithTitle("Window").CreatedBy(user).Build();
        var page = WorkOrderManagePageContext.Create()
            .SignedInAs(user)
            .Editing(order)
            .WithFeatureFlags(new StubFeatureFlags());
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.Find($"[data-testid='{WorkOrderManage.Elements.PrintLink}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.StatusHistory}']").ShouldNotBeNull();
    }

    [Test]
    public async Task WorkOrderPrint_Should_ShowUnavailableAndSkipQueries_When_PrintFlagIsOff()
    {
        var bus = new CountingBus();
        await using var ctx = CreatePrintContext(bus, new StubFeatureFlags().With(FeatureFlagNames.WorkOrderPrint, false));

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Number, "WO-1"));

        component.Find("[data-testid='print-unavailable']").TextContent.ShouldContain("Print view is unavailable");
        bus.SentTypes.ShouldBeEmpty();
    }

    [Test]
    public async Task SlaHealthCard_And_GlobalSearchBox_Should_RenderNothing_When_FlagsAreOff()
    {
        var bus = new CountingBus();
        await using var ctx = CreateDirectComponentContext(bus, new StubFeatureFlags()
            .With(FeatureFlagNames.SlaHealthCard, false)
            .With(FeatureFlagNames.GlobalSearch, false));

        var sla = ctx.Render<SlaHealthCard>();
        var search = ctx.Render<GlobalSearchBox>();

        sla.Markup.Trim().ShouldBeEmpty();
        search.Markup.Trim().ShouldBeEmpty();
        bus.SentTypes.ShouldBeEmpty();
    }

    [Test]
    public async Task SlaHealthCard_And_GlobalSearchBox_Should_RenderContent_When_FlagsAreOn()
    {
        var bus = new CountingBus();
        await using var ctx = CreateDirectComponentContext(bus, new StubFeatureFlags(), JSRuntimeMode.Loose);

        var sla = ctx.Render<SlaHealthCard>();
        var search = ctx.Render<GlobalSearchBox>();

        sla.Find($"[data-testid='{SlaHealthCard.Elements.SlaHealthCard}']").ShouldNotBeNull();
        search.Find("[role='search']").ShouldNotBeNull();
        bus.SentTypes.ShouldContain(typeof(SlaHealthQuery));
    }

    private static BunitContext CreateDirectComponentContext(
        IBus bus,
        IFeatureFlags flags,
        JSRuntimeMode jsMode = JSRuntimeMode.Strict)
    {
        var ctx = new BunitContext();
        ctx.Services.AddLogging();
        ctx.JSInterop.Mode = jsMode;
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton(flags);
        return ctx;
    }

    private static BunitContext CreateNavContext(IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var user = EmployeeBuilder.Create("tlovejoy").WithRole("Pastor", true, false).Build();
        ctx.Services.AddSingleton<IBus>(new StubBus());
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(user));
        ctx.Services.AddSingleton(flags);
        return ctx;
    }

    private static BunitContext CreateAuthContext(IBus bus, IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.Services.AddLogging();
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(flags);
        ctx.Services.AddSingleton(TimeProvider.System);
        var authProvider = new CustomAuthenticationStateProvider(new StubUserSessionStore { Username = "testuser" });
        authProvider.Login("testuser").GetAwaiter().GetResult();
        ctx.Services.AddSingleton<AuthenticationStateProvider>(authProvider);
        return ctx;
    }

    private static BunitContext CreateSettingsContext(IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Strict;
        ctx.Services.AddSingleton(ctx.JSInterop.JSRuntime);
        ctx.Services.AddSingleton<ThemePreferenceService>();
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IBus>(new StubBus());
        ctx.Services.AddSingleton(flags);
        var bunitAuth = ctx.AddAuthorization();
        bunitAuth.SetAuthorized("hsimpson");
        var customAuth = new CustomAuthenticationStateProvider(new StubUserSessionStore());
        customAuth.Login("hsimpson").GetAwaiter().GetResult();
        ctx.Services.AddSingleton<AuthenticationStateProvider>(customAuth);
        ctx.Services.AddSingleton(customAuth);
        return ctx;
    }

    private static BunitContext CreatePrintContext(IBus bus, IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton(new ChurchCalendar(TimeProvider.System));
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(flags);
        return ctx;
    }

    private sealed class CountingBus : StubBus
    {
        public List<Type> SentTypes { get; } = [];

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            SentTypes.Add(request.GetType());
            return base.Send(request);
        }
    }
}
