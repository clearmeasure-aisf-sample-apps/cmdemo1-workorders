using System.Net;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class ForwardedClientAddressTests
{
    private const string Proxy = "100.100.0.9";

    [Test]
    public void Options_ReadsOnlyTheForwardedForHeader()
    {
        ForwardedClientAddress.Options().ForwardedHeaders.ShouldBe(ForwardedHeaders.XForwardedFor);
    }

    [Test]
    public void Options_TakesOnlyTheEntryTheProxyAppended()
    {
        ForwardedClientAddress.Options().ForwardLimit.ShouldBe(1);
    }

    [Test]
    public async Task RateLimitPartition_When_ForwardedFor_IsTheCallerNotTheProxy()
    {
        var context = await ThroughTheMiddlewareAsync("198.51.100.4");

        ApiRateLimitPartitionResolver.Resolve(context, ApiKeyConstants.HeaderName).ShouldBe("ip:198.51.100.4");
    }

    [Test]
    public async Task RateLimitPartition_When_CallerSendsItsOwnForwardedFor_IsStillTheAddressTheProxySaw()
    {
        var context = await ThroughTheMiddlewareAsync("203.0.113.77, 198.51.100.4");

        ApiRateLimitPartitionResolver.Resolve(context, ApiKeyConstants.HeaderName).ShouldBe("ip:198.51.100.4");
    }

    [Test]
    public async Task RateLimitPartition_When_NoForwardedFor_IsTheConnectionAddress()
    {
        var context = await ThroughTheMiddlewareAsync(null);

        ApiRateLimitPartitionResolver.Resolve(context, ApiKeyConstants.HeaderName).ShouldBe($"ip:{Proxy}");
    }

    private static async Task<DefaultHttpContext> ThroughTheMiddlewareAsync(string? forwardedFor)
    {
        var context = new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(Proxy) } };
        context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        var middleware = new ForwardedHeadersMiddleware(
            _ => Task.CompletedTask, NullLoggerFactory.Instance, Options.Create(ForwardedClientAddress.Options()));

        await middleware.Invoke(context);

        return context;
    }
}
