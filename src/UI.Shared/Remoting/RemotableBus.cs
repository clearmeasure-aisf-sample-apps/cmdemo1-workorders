using ClearMeasure.Bootcamp.Core;
using MediatR;

namespace ClearMeasure.Bootcamp.UI.Shared.Remoting;

/// <summary>
/// Client-side <see cref="IBus"/> that forwards <see cref="IRemotableRequest"/> and <see cref="IRemotableEvent"/>
/// messages across <see cref="IPublisherGateway"/> and falls back to local MediatR for in-process messages.
/// </summary>
public class RemotableBus(IMediator mediator, IPublisherGateway gateway)
    : Bus(mediator)
{
    /// <inheritdoc />
    public override async Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
    {
        if (request is IRemotableRequest remotableRequest)
        {
            var result = await gateway.Publish(remotableRequest) ?? throw new InvalidOperationException();
            if (string.IsNullOrWhiteSpace(result.TypeName))
            {
                throw new InvalidOperationException(
                    "Remoting response missing TypeName; server likely returned a non-WebServiceMessage error body.");
            }

            return (TResponse)result.GetBodyObject();
        }

        return await base.Send(request);
    }

    /// <inheritdoc />
    public override async Task Publish(INotification notification)
    {
        if (notification is IRemotableEvent remotableEvent)
        {
            await gateway.Publish(remotableEvent);
            return;
        }

        await base.Publish(notification);
    }
}
