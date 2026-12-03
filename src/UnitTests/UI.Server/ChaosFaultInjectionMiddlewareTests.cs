using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Server.Chaos;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for <see cref="ChaosFaultInjectionMiddleware"/> and <see cref="ChaosFaultBehavior{TRequest, TResponse}"/>.
/// </summary>
[TestFixture]
public class ChaosFaultInjectionMiddlewareTests
{
    [TestCase("/api/ping", null, true, null)]
    [TestCase("/api/ping", "unknown", true, null)]
    [TestCase("/api/ping", "error", false, null)]
    [TestCase("/_healthcheck", "error", true, null)]
    [TestCase("/_healthcheck/detailed", "error", true, null)]
    [TestCase("/api/ping", "latency:50", true, "latency")]
    public async Task Middleware_Should_ArmExpectedFault(
        string path, string? faultHeader, bool flagEnabled, string? expectedFault)
    {
        var state = new ChaosFaultState();
        var mw = NewMiddleware(flagEnabled);
        var context = NewContext(path, faultHeader);
        await mw.InvokeAsync(context, state);
        state.Fault.ShouldBe(expectedFault);
    }

    [Test]
    public async Task Middleware_Should_StoreDbFaultInHttpContextItems()
    {
        var state = new ChaosFaultState();
        var mw = NewMiddleware(true);
        var context = NewContext("/api/blazor-wasm-single-api", "db");
        await mw.InvokeAsync(context, state);
        context.Items["ChaosFault"].ShouldBe("db");
    }

    [Test]
    public async Task Middleware_Should_ClampLatency_When_LatencyExceedsMaximum()
    {
        var state = new ChaosFaultState();
        var mw = NewMiddleware(true);
        var context = NewContext("/api/ping", "latency:999999");
        await mw.InvokeAsync(context, state);
        state.Fault.ShouldBe("latency");
        state.LatencyMilliseconds.ShouldBe(10_000);
    }

    [Test]
    public async Task Middleware_Should_Throw_When_ErrorFault()
    {
        var state = new ChaosFaultState();
        var mw = NewMiddleware(true);
        var context = NewContext("/api/blazor-wasm-single-api", "error");

        var ex = await Should.ThrowAsync<ChaosInjectedException>(() => mw.InvokeAsync(context, state));
        ex.Message.ShouldContain("error");
    }

    [Test]
    public async Task Behavior_Should_Throw_When_DbFaultInHttpContext()
    {
        var accessor = new StubHttpContextAccessor("db");
        var behavior = new ChaosFaultBehavior<object, string>(accessor);

        var ex = await Should.ThrowAsync<ChaosInjectedException>(
            () => behavior.Handle(new object(), () => Task.FromResult("ok"), CancellationToken.None));

        ex.Message.ShouldContain("db");
    }

    [Test]
    public async Task Behavior_Should_CallNext_When_NoFaultInHttpContext()
    {
        var accessor = new StubHttpContextAccessor(null);
        var behavior = new ChaosFaultBehavior<object, string>(accessor);
        var nextCalled = false;

        var result = await behavior.Handle(
            new object(),
            () =>
            {
                nextCalled = true;
                return Task.FromResult("ok");
            },
            CancellationToken.None);

        nextCalled.ShouldBeTrue();
        result.ShouldBe("ok");
    }

    private sealed class StubHttpContextAccessor(string? fault) : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = fault is null
            ? null
            : new DefaultHttpContext { Items = { ["ChaosFault"] = fault } };
    }

    private static ChaosFaultInjectionMiddleware NewMiddleware(bool enabled) =>
        new(_ => Task.CompletedTask, new StubEvaluator(enabled));

    private static DefaultHttpContext NewContext(string path, string? faultHeader)
    {
        var context = new DefaultHttpContext { Request = { Path = path } };
        if (faultHeader is not null)
        {
            context.Request.Headers[ChaosFaultInjectionMiddleware.HeaderName] = faultHeader;
        }

        return context;
    }

    private sealed record StubEvaluator(bool Enabled) : IFeatureFlagEvaluator
    {
        public Task<bool> IsEnabledAsync(string featureName, CancellationToken ct = default) =>
            Task.FromResult(Enabled);

        public Task<bool> IsEnabledAsync(string featureName, string? user, CancellationToken ct = default) =>
            Task.FromResult(Enabled);
    }
}
