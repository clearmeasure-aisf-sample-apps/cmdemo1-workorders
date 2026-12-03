using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.McpServer;
using Microsoft.AspNetCore.Http.Features;

namespace ClearMeasure.Bootcamp.UI.Server.Notifications;

/// <summary>
/// Accepts WebSocket upgrades at <see cref="Path"/> and keeps connections open until the client closes.
/// </summary>
public sealed class RealtimeNotificationWebSocketMiddleware(
    RequestDelegate next,
    IRealtimeNotificationHub hub)
{
    public const string Path = "/ws/notifications";

    public Task InvokeAsync(HttpContext context) =>
        context.Request.Path.Equals(Path, StringComparison.OrdinalIgnoreCase)
            ? HandleNotificationsPathAsync(context)
            : next(context);

    private async Task HandleNotificationsPathAsync(HttpContext context)
    {
        if (!await IsFeatureEnabledAsync(context).ConfigureAwait(false))
        {
            await McpServerApplication.WriteFeatureDisabledProblemAsync(
                context, FeatureFlagNames.RealtimeNotifications).ConfigureAwait(false);
            return;
        }

        await AcceptOrRejectUpgradeAsync(context).ConfigureAwait(false);
    }

    private static Task<bool> IsFeatureEnabledAsync(HttpContext context)
    {
        var evaluator = context.Features.Get<IServiceProvidersFeature>()
            ?.RequestServices.GetService<IFeatureFlagEvaluator>();
        return evaluator is null
            ? Task.FromResult(true)
            : evaluator.IsEnabledAsync(
                FeatureFlagNames.RealtimeNotifications,
                context.User.Identity?.Name,
                context.RequestAborted);
    }

    private async Task AcceptOrRejectUpgradeAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await HoldWebSocketConnectionAsync(context).ConfigureAwait(false);
    }

    private async Task HoldWebSocketConnectionAsync(HttpContext context)
    {
        using var socket = await context.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
        var id = hub.Register(socket);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Client disconnected or request aborted.
        }
        finally
        {
            hub.Remove(id);
        }
    }
}
