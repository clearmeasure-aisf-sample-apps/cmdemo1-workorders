using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class DetailedHealthAuthMiddlewareTests
{
    [Test]
    public async Task InvokeAsync_Returns401_When_AnonymousDetailedHealthWithKeyConfigured()
    {
        var next = new NextRecorder();
        var context = new DefaultHttpContext { Request = { Path = "/api/v1.0/health/detailed" } };

        await new DetailedHealthAuthMiddleware(next.Invoke)
            .InvokeAsync(context, Options.Create(ApiKeyAuthenticationOptionsMother.Enabled()), new StubHostEnvironment("tdd"));

        context.Response.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        next.Calls.ShouldBe(0);
    }

    [Test]
    public async Task InvokeAsync_CallsNext_When_KeyHeaderMatches()
    {
        var next = new NextRecorder();
        var context = new DefaultHttpContext { Request = { Path = "/api/health/detailed" } };
        context.Request.Headers["X-Api-Key"] = ApiKeyAuthenticationOptionsMother.ValidationKey;

        await new DetailedHealthAuthMiddleware(next.Invoke)
            .InvokeAsync(context, Options.Create(ApiKeyAuthenticationOptionsMother.Enabled()), new StubHostEnvironment("tdd"));

        next.Calls.ShouldBe(1);
    }

    private sealed class StubHostEnvironment(string environmentName) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "/";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
