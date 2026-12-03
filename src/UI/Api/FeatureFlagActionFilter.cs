using System.Reflection;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClearMeasure.Bootcamp.UI.Api;

/// <summary>
/// Enforces <see cref="RequiresFeatureAttribute"/> on MVC controllers and actions, returning HTTP 403
/// <c>application/problem+json</c> when any required feature flag (or its parent dependency) is disabled.
/// </summary>
public sealed class FeatureFlagActionFilter(IFeatureFlagEvaluator evaluator) : IAsyncActionFilter
{
    private const string ProblemType = "https://tools.ietf.org/html/rfc9110#section-15.5.4";
    private static readonly JsonSerializerOptions ProblemJsonOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    async Task IAsyncActionFilter.OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = new GateCheckRequest(
            GetRequiredFlags(context.ActionDescriptor),
            context.HttpContext.User.Identity?.Name,
            context.HttpContext.RequestAborted);
        var disabledFlag = await FindDisabledFlagAtAsync(request, 0);
        await ApplyGateResultAsync(context, next, disabledFlag);
    }

    private static Task ApplyGateResultAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next,
        string? disabledFlag)
    {
        if (disabledFlag is null)
        {
            return next();
        }

        context.Result = DisabledResult(disabledFlag, context.HttpContext.Request.Path);
        return Task.CompletedTask;
    }

    private async Task<string?> FindDisabledFlagAtAsync(GateCheckRequest request, int index)
    {
        if (index >= request.Flags.Length)
        {
            return null;
        }

        var flag = request.Flags[index];
        return await evaluator.IsEnabledAsync(flag, request.UserName, request.CancellationToken)
            ? await FindDisabledFlagAtAsync(request, index + 1)
            : flag;
    }

    private sealed record GateCheckRequest(string[] Flags, string? UserName, CancellationToken CancellationToken);

    private static string[] GetRequiredFlags(ActionDescriptor descriptor) =>
        GetRequiredAttributes(descriptor)
            .SelectMany(attribute => FeatureFlagCatalog.GetAllRequiredFlags(attribute.FeatureName))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    private static IEnumerable<RequiresFeatureAttribute> GetRequiredAttributes(ActionDescriptor descriptor)
    {
        var fromEndpoint = descriptor.EndpointMetadata.OfType<RequiresFeatureAttribute>();
        if (descriptor is not ControllerActionDescriptor controllerAction)
        {
            return fromEndpoint;
        }

        return fromEndpoint
            .Concat(controllerAction.ControllerTypeInfo.GetCustomAttributes<RequiresFeatureAttribute>(inherit: true))
            .Concat(controllerAction.MethodInfo.GetCustomAttributes<RequiresFeatureAttribute>(inherit: true));
    }

    private static ContentResult DisabledResult(string featureName, PathString requestPath)
    {
        var problem = new ProblemDetails
        {
            Type = ProblemType,
            Title = "Feature disabled",
            Status = StatusCodes.Status403Forbidden,
            Detail = $"The {featureName} feature is disabled, so this endpoint cannot run.",
            Instance = requestPath,
            Extensions = { ["feature"] = featureName }
        };

        return new ContentResult
        {
            StatusCode = StatusCodes.Status403Forbidden,
            ContentType = "application/problem+json",
            Content = JsonSerializer.Serialize(problem, ProblemJsonOptions)
        };
    }
}
