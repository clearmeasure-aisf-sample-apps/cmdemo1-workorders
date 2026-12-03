using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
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
        var result = context.Result.ShouldBeOfType<ContentResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        result.ContentType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(result.Content!);
        problem.RootElement.GetProperty("status").GetInt32().ShouldBe(StatusCodes.Status403Forbidden);
        problem.RootElement.GetProperty("title").GetString().ShouldBe("Feature disabled");
        problem.RootElement.GetProperty("feature").GetString().ShouldBe(FeatureFlagNames.VendorManagement);
        problem.RootElement.GetProperty("detail").GetString()!.ShouldContain(FeatureFlagNames.VendorManagement);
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

    [Test]
    public async Task OnActionExecutionAsync_Should_EnforceControllerAndActionAttributes_And_PassUserName()
    {
        var evaluator = new StubEvaluator { [FeatureFlagNames.BuildingManagement] = true };
        IAsyncActionFilter filter = new FeatureFlagActionFilter(evaluator);
        var httpContext = new DefaultHttpContext
        {
            Request = { Path = "/api/probe" },
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "tlovejoy")], "test"))
        };
        var descriptor = new ControllerActionDescriptor
        {
            ControllerTypeInfo = typeof(ProbeController).GetTypeInfo(),
            MethodInfo = typeof(ProbeController).GetMethod(nameof(ProbeController.Run))!,
            EndpointMetadata = []
        };
        var context = new ActionExecutingContext(
            new ActionContext(httpContext, new RouteData(), descriptor),
            [],
            new Dictionary<string, object?>(),
            new object());

        await filter.OnActionExecutionAsync(context, () => Task.FromResult(ExecutedContext(context)));

        var result = context.Result.ShouldBeOfType<ContentResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        evaluator.LastUserName.ShouldBe("tlovejoy");
        evaluator.Checked.ShouldBe([FeatureFlagNames.BuildingManagement, FeatureFlagNames.VendorManagement]);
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

    [RequiresFeature(FeatureFlagNames.BuildingManagement)]
    private sealed class ProbeController
    {
        [RequiresFeature(FeatureFlagNames.VendorManagement)]
        public void Run()
        {
        }
    }

    private sealed class StubEvaluator : Dictionary<string, bool>, IFeatureFlagEvaluator
    {
        public List<string> Checked { get; } = [];
        public string? LastUserName { get; private set; }

        public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
            IsEnabledAsync(featureName, null, cancellationToken);

        public Task<bool> IsEnabledAsync(
            string featureName,
            string? userName,
            CancellationToken cancellationToken = default)
        {
            LastUserName = userName;
            Checked.Add(featureName);
            return Task.FromResult(TryGetValue(featureName, out var enabled) && enabled);
        }
    }
}
