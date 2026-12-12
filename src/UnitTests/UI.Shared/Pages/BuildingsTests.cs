using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class BuildingsTests
{
    [Test]
    public async Task Buildings_OnInitialized_ShouldLoadBuildingsAndRooms()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
            component.Markup.ShouldContain("Main Building"));
    }

    [Test]
    public async Task Buildings_ShouldShowHelpLineDirectlyUnderSubtitle()
    {
        await using var ctx = CreateContext();

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        var subtitle = component.Find("[data-testid='buildings-subtitle']");
        subtitle.TextContent.ShouldBe("Work orders by facility and location.");
        var helpLine = subtitle.NextElementSibling;
        helpLine.ShouldNotBeNull();
        helpLine.GetAttribute("data-testid").ShouldBe("buildings-help-line");
        helpLine.TextContent.ShouldBe("Need a new building? Ask your administrator.");
    }

    [Test]
    public async Task Buildings_WhenNoBuildingsExist_ShouldShowEmptyState()
    {
        var bus = new StubBusBuildings { BuildingsToReturn = Array.Empty<BuildingSummary>() };
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var empty = component.Find(".buildings-empty-state");
            var role = empty.GetAttribute("role");
            role.ShouldNotBeNull();
            role.ShouldBe("status");
            empty.TextContent.ShouldContain("No work orders found");
        });
    }

    [Test]
    public async Task Buildings_ShouldDisplayBuildingCards()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            component.FindAll(".building-card").Count.ShouldBeGreaterThan(0);
            component.Markup.ShouldContain("Main Building");
            component.Markup.ShouldContain("Annex");
        });
    }

    [Test]
    public async Task Buildings_ShouldDisplayRoomsUnderBuildings()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var roomItems = component.FindAll(".room-item");
            roomItems.Count.ShouldBeGreaterThan(0);
            component.Markup.ShouldContain("Room 101");
        });
    }

    [Test]
    public async Task Buildings_WhenBuildingManagementOff_DoesNotLoadData()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus, new StubFeatureFlags(buildingManagement: false));

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var unavailable = component.Find("[data-testid='buildings-unavailable']");
            unavailable.GetAttribute("role").ShouldBe("status");
            unavailable.TextContent.ShouldContain("Buildings & Rooms is unavailable");
            component.FindAll(".building-card").Count.ShouldBe(0);
            component.Markup.ShouldNotContain("Main Building");
        });
        bus.SendCallCount.ShouldBe(0);
    }

    [Test]
    public async Task Buildings_ShouldDisplayWorkOrderCounts()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            component.Markup.ShouldContain("Open");
            component.Markup.ShouldContain("Overdue");
            component.Markup.ShouldContain("Completed 30d");
        });
    }

    [Test]
    public async Task Buildings_CountLinks_NavigateToSearchWithCorrectFilters()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var openLink = component.Find("[data-testid='room-open-link-Main Building-Room 101']");
            var href = openLink.GetAttribute("href");
            href.ShouldNotBeNull();
            href.ShouldContain("workorder/search");
            href.ShouldContain("Building=Main%20Building");
            href.ShouldContain("Room=Room%20101");
            href.ShouldContain("OpenOnly=true");
        });
    }

    [Test]
    public async Task Buildings_OverdueCountLinks_IncludeOverdueFilter()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var overdueLink = component.Find("[data-testid='room-overdue-link-Main Building-Room 101']");
            var href = overdueLink.GetAttribute("href");
            href.ShouldNotBeNull();
            href.ShouldContain("OverdueOnly=true");
        });
    }

    [Test]
    public async Task Buildings_CompletedCountLinks_IncludeCompletedFilter()
    {
        var bus = new StubBusBuildings();
        await using var ctx = CreateContext(bus);

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var completedLink = component.Find("[data-testid='room-completed-link-Main Building-Room 101']");
            var href = completedLink.GetAttribute("href");
            href.ShouldNotBeNull();
            href.ShouldContain("Status=Complete");
            href.ShouldContain("CompletedWithinDays=30");
        });
    }

    [Test]
    public async Task Buildings_NoBuildingLabel_UsesSpecialParameter()
    {
        var bus = BusFor(new BuildingSummary
        {
            Building = "",
            Rooms =
            [
                new RoomSummary
                {
                    Room = "", OpenCount = 5, OverdueCount = 2,
                    CompletedLast30Days = 8, TotalCount = 15
                }
            ]
        });
        await using var ctx = CreateContext(bus);
        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            var link = component.Find("[data-testid='room-open-link-No building-No room']");
            link.GetAttribute("href")!.ShouldContain("NoBuilding=true");
            link.GetAttribute("href")!.ShouldContain("NoRoom=true");
        });
    }

    [Test]
    public async Task Buildings_CountLinks_AriaLabelsIncludeBuildingAndRoom()
    {
        var bus = BusFor(new BuildingSummary
        {
            Building = "A",
            Rooms =
            [
                new RoomSummary
                {
                    Room = "101", OpenCount = 3, OverdueCount = 1,
                    CompletedLast30Days = 2, TotalCount = 6
                }
            ]
        });
        await using var ctx = CreateContext(bus);
        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            AriaLabel(component, "room-open-link-A-101").ShouldBe("3 Open in A, 101");
            AriaLabel(component, "room-overdue-link-A-101").ShouldBe("1 Overdue in A, 101");
            AriaLabel(component, "room-completed-link-A-101").ShouldBe("2 Completed 30d in A, 101");
        });
    }

    [Test]
    public async Task Buildings_CountLinks_EmptyBuildingAndRoom_AriaLabelsUseFallbackNames()
    {
        var bus = BusFor(new BuildingSummary
        {
            Building = "",
            Rooms =
            [
                new RoomSummary
                {
                    Room = "", OpenCount = 5, OverdueCount = 2,
                    CompletedLast30Days = 8, TotalCount = 15
                }
            ]
        });
        await using var ctx = CreateContext(bus);
        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Buildings>());

        await component.WaitForAssertionAsync(() =>
        {
            AriaLabel(component, "room-open-link-No building-No room")
                .ShouldBe("5 Open in No building, No room");
            AriaLabel(component, "room-overdue-link-No building-No room")
                .ShouldBe("2 Overdue in No building, No room");
            AriaLabel(component, "room-completed-link-No building-No room")
                .ShouldBe("8 Completed 30d in No building, No room");
        });
    }

    private static StubBusBuildings BusFor(BuildingSummary building) =>
        new() { BuildingsToReturn = [building] };

    private static string? AriaLabel(IRenderedComponent<CascadingAuthenticationState> component, string testId) =>
        component.Find($"[data-testid='{testId}']").GetAttribute("aria-label");

    private static BunitContext CreateContext(StubBusBuildings? bus = null, StubFeatureFlags? featureFlags = null)
    {
        var ctx = new BunitContext();
        ctx.Services.AddSingleton<IBus>(bus ?? new StubBusBuildings());
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IFeatureFlags>(featureFlags ?? new StubFeatureFlags());
        ctx.Services.AddSingleton(TimeProvider.System);

        var bunitAuth = ctx.AddAuthorization();
        bunitAuth.SetAuthorized("testuser");
        var customAuth = new CustomAuthenticationStateProvider(new StubUserSessionStore());
        customAuth.Login("testuser").GetAwaiter().GetResult();
        ctx.Services.AddSingleton<AuthenticationStateProvider>(customAuth);
        ctx.Services.AddSingleton(customAuth);

        return ctx;
    }
}

/// <summary>
/// Stub bus for Buildings tests that returns predefined building and room data.
/// </summary>
public class StubBusBuildings : StubBus
{
    public BuildingSummary[] BuildingsToReturn { get; init; } =
    [
        new()
        {
            Building = "Main Building",
            Rooms =
            [
                new RoomSummary { Room = "Room 101", OpenCount = 5, OverdueCount = 2, CompletedLast30Days = 8, TotalCount = 15 },
                new RoomSummary { Room = "Room 102", OpenCount = 3, OverdueCount = 1, CompletedLast30Days = 6, TotalCount = 10 }
            ]
        },
        new()
        {
            Building = "Annex",
            Rooms = [new RoomSummary { Room = "Room 201", OpenCount = 2, OverdueCount = 0, CompletedLast30Days = 4, TotalCount = 6 }]
        }
    ];

    public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
    {
        if (request is BuildingRoomSummaryQuery)
        {
            return Task.FromResult<TResponse>((TResponse)(object)BuildingsToReturn);
        }

        return base.Send(request);
    }
}
