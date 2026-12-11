using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Client.Authentication;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

/// <summary>
/// Shared bUnit host builders for feature flag component tests across rollout waves.
/// </summary>
internal static class FeatureFlagTestContext
{
    public static CountingStubBus CreateCountingBus(params WorkOrder[] orders) => new(orders);

    public sealed class CountingStubBus(params WorkOrder[] orders) : StubBus(orders)
    {
        public List<Type> SentTypes { get; } = [];

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            SentTypes.Add(request.GetType());
            return base.Send(request);
        }
    }

    public static BunitContext CreateNavContext(IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        var user = EmployeeBuilder.Create("tlovejoy").WithRole("Pastor", true, false).Build();
        ctx.Services.AddSingleton<IBus>(new StubBus());
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton<IUserSession>(new StubUserSession(user));
        ctx.Services.AddSingleton(flags);
        ctx.Services.AddSingleton(TimeProvider.System);
        return ctx;
    }

    public static BunitContext CreateAuthContext(IBus bus, IFeatureFlags flags)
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

    public static BunitContext CreatePrintContext(IBus bus, IFeatureFlags flags)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton(new ChurchCalendar(TimeProvider.System));
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(flags);
        return ctx;
    }
}
