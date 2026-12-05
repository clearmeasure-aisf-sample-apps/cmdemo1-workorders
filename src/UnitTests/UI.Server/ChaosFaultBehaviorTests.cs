using ClearMeasure.Bootcamp.UI.Server.Chaos;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// Unit tests for <see cref="ChaosFaultBehavior{TRequest, TResponse}"/>.
/// </summary>
[TestFixture]
public class ChaosFaultBehaviorTests
{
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
}
