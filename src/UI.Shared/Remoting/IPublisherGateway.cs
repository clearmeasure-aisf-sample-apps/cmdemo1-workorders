using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;

namespace ClearMeasure.Bootcamp.UI.Shared.Remoting;

/// <summary>Publishes remotable queries, commands, and events to the server single-API endpoint.</summary>
public interface IPublisherGateway
{
    /// <summary>Sends a remotable request and returns the deserialized response envelope.</summary>
    Task<WebServiceMessage?> Publish(IRemotableRequest request);

    /// <summary>Publishes a remotable event without expecting a response body.</summary>
    Task Publish(IRemotableEvent @event);
}
