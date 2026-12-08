using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Api;

[TestFixture]
public class RateLimitingPartitionKeyTests
{
    [Test]
    public void Should_UseApiKeyPartition_When_HeaderPresent()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers[ApiKeyConstants.HeaderName] = "secret-1";
        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("key:secret-1");
    }

    [Test]
    public void Should_UseIpPartition_When_NoApiKey()
    {
        var ctx = new DefaultHttpContext
        {
            Connection = { RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.5") }
        };
        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("ip:10.0.0.5");
    }

    [Test]
    public void Should_UseAnonymousPartition_When_NoIpAndNoKey()
    {
        var ctx = new DefaultHttpContext();
        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("anonymous");
    }

    [Test]
    public void Should_UseSignedInUserPartition_When_FeatureFlagUserHeaderPresent()
    {
        var ctx = ContextFrom("10.0.0.5", FeatureFlagUserHeader.Encode("jane doe"));

        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("ip:10.0.0.5|signed-in:jane doe");
    }

    [Test]
    public void Should_KeepUsersOnOneAddressApart_When_TheirHeadersDiffer()
    {
        var jane = ApiRateLimitPartitionResolver.Resolve(ContextFrom("10.0.0.5", "jane"), ApiKeyConstants.HeaderName);
        var joe = ApiRateLimitPartitionResolver.Resolve(ContextFrom("10.0.0.5", "joe"), ApiKeyConstants.HeaderName);

        jane.ShouldNotBe(joe);
    }

    [Test]
    public void Should_PreferTheApiKey_When_BothKeyAndUserHeaderPresent()
    {
        var ctx = ContextFrom("10.0.0.5", "jane");
        ctx.Request.Headers[ApiKeyConstants.HeaderName] = "secret-1";

        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("key:secret-1");
    }

    [Test]
    public void Should_FallBackToIpPartition_When_UserHeaderIsBlank()
    {
        var ctx = ContextFrom("10.0.0.5", "   ");

        ApiRateLimitPartitionResolver.Resolve(ctx, ApiKeyConstants.HeaderName).ShouldBe("ip:10.0.0.5");
    }

    private static DefaultHttpContext ContextFrom(string remoteIp, string userHeader)
    {
        var ctx = new DefaultHttpContext { Connection = { RemoteIpAddress = System.Net.IPAddress.Parse(remoteIp) } };
        ctx.Request.Headers[FeatureFlagUserHeader.Name] = userHeader;
        return ctx;
    }
}
