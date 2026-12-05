using System.Security.Claims;
using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class DetailedHealthAuthGuardTests
{
    [TestCase("/api/health/detailed", true)]
    [TestCase("/api/v1.0/health/detailed", true)]
    [TestCase("/API/Health/Detailed", true)]
    [TestCase("/api/health", false)]
    [TestCase("/api/v1.0/health", false)]
    [TestCase("/_healthcheck", false)]
    [TestCase("/health/detailed", false)]
    [TestCase(null, false)]
    public void IsDetailedHealthPath_ReturnsExpected_When_PathGiven(string? path, bool expected)
    {
        DetailedHealthAuthGuard.IsDetailedHealthPath(path).ShouldBe(expected, path);
    }

    [Test]
    public void IsAllowed_Allows_When_KeyConfiguredAndHeaderMatches()
    {
        var context = CreateContext("/api/health/detailed");
        context.Request.Headers["X-Api-Key"] = ApiKeyAuthenticationOptionsMother.ValidationKey;

        DetailedHealthAuthGuard.IsAllowed(context, ApiKeyAuthenticationOptionsMother.Enabled(), Environment(Environments.Production)).ShouldBeTrue();
    }

    [Test]
    public void IsAllowed_Refuses_When_KeyConfiguredAndHeaderMissingEvenInDevelopment()
    {
        var context = CreateContext("/api/health/detailed");

        DetailedHealthAuthGuard.IsAllowed(context, ApiKeyAuthenticationOptionsMother.Enabled(), Environment(Environments.Development)).ShouldBeFalse();
    }

    [Test]
    public void IsAllowed_Refuses_When_KeyOffAndAnonymousOutsideDevelopment()
    {
        var context = CreateContext("/api/health/detailed");

        DetailedHealthAuthGuard.IsAllowed(context, ApiKeyAuthenticationOptionsMother.Disabled(), Environment("tdd")).ShouldBeFalse();
    }

    [Test]
    public void IsAllowed_Allows_When_KeyOffAndCallerAuthenticated()
    {
        var context = CreateContext("/api/health/detailed");
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "tlovejoy")], "Test"));

        DetailedHealthAuthGuard.IsAllowed(context, ApiKeyAuthenticationOptionsMother.Disabled(), Environment(Environments.Production)).ShouldBeTrue();
    }

    [Test]
    public void IsAllowed_Allows_When_KeyOffInDevelopment()
    {
        var context = CreateContext("/api/health/detailed");

        DetailedHealthAuthGuard.IsAllowed(context, ApiKeyAuthenticationOptionsMother.Disabled(), Environment(Environments.Development)).ShouldBeTrue();
    }

    [Test]
    public async Task InvokeAsync_Returns401AndSkipsNext_When_AnonymousDetailedHealthOnTdd()
    {
        var context = CreateContext("/api/health/detailed");
        var next = new NextRecorder();

        await DetailedHealthAuthGuard.InvokeAsync(context, next.Invoke, ApiKeyAuthenticationOptionsMother.Disabled(), Environment("tdd"));

        context.Response.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        next.Calls.ShouldBe(0);
    }

    [Test]
    public async Task InvokeAsync_CallsNext_When_AnonymousSimpleHealthOnTdd()
    {
        var context = CreateContext("/api/health");
        var next = new NextRecorder();

        await DetailedHealthAuthGuard.InvokeAsync(context, next.Invoke, ApiKeyAuthenticationOptionsMother.Disabled(), Environment("tdd"));

        next.Calls.ShouldBe(1);
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    private static DefaultHttpContext CreateContext(string path) =>
        new() { Request = { Path = path }, Response = { Body = new MemoryStream() } };

    private static HostingEnvironment Environment(string name) => new() { EnvironmentName = name };
}
