using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.DataAccess.FeatureFlags;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UnitTests.DataAccess;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class HttpRequestFeatureFlagUserTests
{
    [Test]
    public void UserName_Should_ReturnTheHeaderValue_When_TheRequestCarriesTheHeader()
    {
        var accessor = AccessorFor("board-view");

        accessor.UserName.ShouldBe("board-view");
    }

    [Test]
    public void UserName_Should_BeNull_When_TheRequestHasNoHeader()
    {
        var accessor = AccessorFor(null);

        accessor.UserName.ShouldBeNull();
    }

    [Test]
    public void UserName_Should_BeNull_When_ThereIsNoRequest()
    {
        var accessor = new HttpRequestFeatureFlagUser(new HttpContextAccessor());

        accessor.UserName.ShouldBeNull();
    }

    [Test]
    public async Task IsEnabledAsync_Should_EvaluateForTheUserInTheRequestHeader_When_EvaluatorReadsTheRequest()
    {
        var provider = new TargetingStubFeatureProvider();
        var contexts = new HttpContextAccessor();
        var evaluator = BuildEvaluator(provider, contexts);

        contexts.HttpContext = ContextWithUserHeader(TargetingStubFeatureProvider.EarlyAccessUser);
        var rolloutUser = await evaluator.IsEnabledAsync(FeatureFlagNames.EarlyAccessBanner);
        contexts.HttpContext = ContextWithUserHeader(TargetingStubFeatureProvider.OtherUser);
        var otherUser = await evaluator.IsEnabledAsync(FeatureFlagNames.EarlyAccessBanner);
        contexts.HttpContext = null;
        var backgroundWork = await evaluator.IsEnabledAsync(FeatureFlagNames.EarlyAccessBanner);

        rolloutUser.ShouldBeTrue();
        otherUser.ShouldBeFalse();
        backgroundWork.ShouldBeFalse();
    }

    private static HttpRequestFeatureFlagUser AccessorFor(string? userName) =>
        new(new HttpContextAccessor { HttpContext = ContextWithUserHeader(userName) });

    private static DefaultHttpContext ContextWithUserHeader(string? userName)
    {
        var context = new DefaultHttpContext();
        if (userName is not null)
        {
            context.Request.Headers[FeatureFlagUserHeader.Name] = FeatureFlagUserHeader.Encode(userName);
        }

        return context;
    }

    private static RuntimeFeatureFlagEvaluator BuildEvaluator(TargetingStubFeatureProvider provider, HttpContextAccessor contexts) =>
        new(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [RuntimeFeatureFlagEvaluator.ClientIdentifierKey] = "client-123"
                })
                .Build(),
            NullLoggerFactory.Instance,
            _ => provider,
            new HttpRequestFeatureFlagUser(contexts));
}
