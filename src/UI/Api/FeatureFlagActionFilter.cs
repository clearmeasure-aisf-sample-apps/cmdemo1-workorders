using System.Reflection;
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

    /// <inheritdoc />
    async Task IAsyncActionFilter.OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var attributes = GetRequiredAttributes(context.ActionDescriptor);
        if (attributes.Length == 0)
        {
            await next();
            return;
        }

        var userName = context.HttpContext.User.Identity?.Name;
        var cancellationToken = context.HttpContext.RequestAborted;
        foreach (var attribute in attributes)
        {
            if (await FindDisabledFlagAsync(attribute.FeatureName, userName, cancellationToken) is { } disabledFlag)
            {
                context.Result = DisabledResult(disabledFlag, context.HttpContext.Request.Path);
                return;
            }
        }

        await next();
    }

    private async Task<string?> FindDisabledFlagAsync(
        string featureName,
        string? userName,
        CancellationToken cancellationToken)
    {
        foreach (var required in FeatureFlagCatalog.GetAllRequiredFlags(featureName))
        {
            if (!await evaluator.IsEnabledAsync(required, userName, cancellationToken))
            {
                return required;
            }
        }

        return null;
    }

    private static RequiresFeatureAttribute[] GetRequiredAttributes(ActionDescriptor descriptor)
    {
        var attributes = descriptor.EndpointMetadata.OfType<RequiresFeatureAttribute>();
        if (descriptor is ControllerActionDescriptor controllerAction)
        {
            attributes = attributes
                .Concat(controllerAction.ControllerTypeInfo.GetCustomAttributes<RequiresFeatureAttribute>(inherit: true))
                .Concat(controllerAction.MethodInfo.GetCustomAttributes<RequiresFeatureAttribute>(inherit: true));
        }

        return attributes.DistinctBy(attribute => attribute.FeatureName, StringComparer.Ordinal).ToArray();
    }

    private static ObjectResult DisabledResult(string featureName, PathString requestPath)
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

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status403Forbidden,
            ContentTypes = { "application/problem+json" }
        };
    }
}
