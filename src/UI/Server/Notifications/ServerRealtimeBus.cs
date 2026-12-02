using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared;
using MediatR;

namespace ClearMeasure.Bootcamp.UI.Server.Notifications;

/// <summary>
/// After MediatR publishes, pushes <see cref="IRemotableEvent"/> to WebSocket subscribers when
/// <see cref="FeatureFlagNames.RealtimeNotifications"/> is enabled.
/// </summary>
public sealed class ServerRealtimeBus(
    IMediator mediator,
    IRealtimeNotificationHub hub,
    IFeatureFlagEvaluator? featureFlags = null) : Bus(mediator)
{
    public override async Task Publish(INotification notification)
    {
        await base.Publish(notification).ConfigureAwait(false);

        if (!await ShouldBroadcastAsync(notification).ConfigureAwait(false))
        {
            return;
        }

        await Task.Run(async () => await hub.BroadcastRemotableEventAsync(
                (IRemotableEvent)notification).ConfigureAwait(false))
            .ConfigureAwait(false);
    }

    private async Task<bool> ShouldBroadcastAsync(INotification notification) =>
        notification is IRemotableEvent && await IsRealtimeEnabledAsync().ConfigureAwait(false);

    private async Task<bool> IsRealtimeEnabledAsync() =>
        featureFlags is null || await featureFlags.IsEnabledAsync(FeatureFlagNames.RealtimeNotifications).ConfigureAwait(false);
}
