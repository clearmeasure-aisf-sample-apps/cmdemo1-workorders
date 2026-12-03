using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.LlmGateway;
using MediatR;
using Microsoft.Extensions.AI;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.LlmGateway;

/// <summary>
/// Exercises <see cref="ChatClientFactory.GetChatClient"/> end to end (config query through the bus,
/// availability check, and client construction) so the method is covered by the integration run
/// independent of the host's background services or a live Azure OpenAI endpoint.
/// </summary>
[TestFixture]
public class ChatClientFactoryGetClientTests
{
    [Test]
    public async Task GetChatClient_WhenStubConfigured_ReturnsTracedStubClient()
    {
        var factory = CreateFactory(useStub: true);

        var client = await factory.GetChatClient();

        client.ShouldNotBeNull();
    }

    [Test]
    public async Task GetChatClient_WhenNotConfigured_ThrowsUnavailable()
    {
        var factory = CreateFactory(useStub: false);

        await Should.ThrowAsync<InvalidOperationException>(() => factory.GetChatClient());
    }

    private static ChatClientFactory CreateFactory(string? apiKey = null, string? url = null, string? model = null, bool useStub = false)
    {
        var stubBus = new StubConfigBus(new ChatClientConfig
        {
            AiOpenAiApiKey = apiKey,
            AiOpenAiUrl = url,
            AiOpenAiModel = model,
            UseStubChatClient = useStub
        });
        return new ChatClientFactory(stubBus);
    }

    private sealed class StubConfigBus(ChatClientConfig config) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is ChatClientConfigQuery)
            {
                return Task.FromResult((TResponse)(object)config);
            }
            throw new NotSupportedException();
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();
        public Task Publish(INotification notification) => throw new NotSupportedException();
    }
}
