using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Api;

[TestFixture]
public class FeatureFlagActionFilterTests
{
    [Test]
    public async Task OnActionExecutionAsync_Should_Return403Problem_When_RequiredFlagIsOff()
    {
        var evaluator = new StubEvaluator();
        IAsyncActionFilter filter = new FeatureFlagActionFilter(evaluator);
        var context = CreateContext("/api/work-orders/bulk-import", new RequiresFeatureAttribute(FeatureFlagNames.VendorManagement));
        var nextCalled = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(ExecutedContext(context));
        });

        nextCalled.ShouldBeFalse();
        var result = context.Result.ShouldBeOfType<ObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        result.ContentTypes.ShouldContain("application/problem+json");
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Status.ShouldBe(StatusCodes.Status403Forbidden);
        problem.Title.ShouldBe("Feature disabled");
        problem.Extensions["feature"].ShouldBe(FeatureFlagNames.VendorManagement);
        problem.Detail.ShouldNotBeNull();
        problem.Detail.ShouldContain(FeatureFlagNames.VendorManagement);
    }

    [Test]
    public async Task OnActionExecutionAsync_Should_InvokeNext_When_RequiredFlagIsOn()
    {
        var evaluator = new StubEvaluator { [FeatureFlagNames.VendorManagement] = true };
        IAsyncActionFilter filter = new FeatureFlagActionFilter(evaluator);
        var context = CreateContext("/api/work-orders/bulk-import", new RequiresFeatureAttribute(FeatureFlagNames.VendorManagement));
        var nextCalled = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(ExecutedContext(context));
        });

        nextCalled.ShouldBeTrue();
        context.Result.ShouldBeNull();
    }

    [Test]
    public async Task OnActionExecutionAsync_Should_SkipEvaluator_When_EndpointHasNoRequiresFeature()
    {
        var evaluator = new StubEvaluator();
        IAsyncActionFilter filter = new FeatureFlagActionFilter(evaluator);
        var context = CreateContext("/api/ping");
        var nextCalled = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextCalled = true;
            return Task.FromResult(ExecutedContext(context));
        });

        nextCalled.ShouldBeTrue();
        evaluator.Checked.ShouldBeEmpty();
    }

    private static ActionExecutingContext CreateContext(string path, params object[] metadata)
    {
        var httpContext = new DefaultHttpContext { Request = { Path = path } };
        var descriptor = new ActionDescriptor { EndpointMetadata = [.. metadata] };
        var actionContext = new ActionContext(httpContext, new RouteData(), descriptor);
        return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new object());
    }

    private static ActionExecutedContext ExecutedContext(ActionExecutingContext context) =>
        new(context, [], context.Controller);

    private sealed class StubEvaluator : Dictionary<string, bool>, IFeatureFlagEvaluator
    {
        public List<string> Checked { get; } = [];

        public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
            IsEnabledAsync(featureName, null, cancellationToken);

        public Task<bool> IsEnabledAsync(
            string featureName,
            string? userName,
            CancellationToken cancellationToken = default)
        {
            Checked.Add(featureName);
            return Task.FromResult(TryGetValue(featureName, out var enabled) && enabled);
        }
    }
}
