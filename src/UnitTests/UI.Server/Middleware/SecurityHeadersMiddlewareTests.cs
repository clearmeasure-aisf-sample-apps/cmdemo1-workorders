using ClearMeasure.Bootcamp.UI.Server.Middleware;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Middleware;

[TestFixture]
public class SecurityHeadersMiddlewareTests
{
    [Test]
    public async Task InvokeAsync_Should_SetNosniff()
    {
        var context = new DefaultHttpContext();

        await new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);

        context.Response.Headers["X-Content-Type-Options"].Single().ShouldBe("nosniff");
    }

    [Test]
    public async Task InvokeAsync_Should_DenyFraming()
    {
        var context = new DefaultHttpContext();

        await new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);

        context.Response.Headers["X-Frame-Options"].Single().ShouldBe("DENY");
        context.Response.Headers["Content-Security-Policy"].Single().ShouldBe("frame-ancestors 'none'");
    }

    [Test]
    public async Task InvokeAsync_Should_CallNext()
    {
        var context = new DefaultHttpContext();
        var called = false;

        await new SecurityHeadersMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        }).InvokeAsync(context);

        called.ShouldBeTrue();
    }
}
