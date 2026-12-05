using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.LlmGateway;
using MediatR;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

/// <summary>
/// Covers every branch of <see cref="ChatClientFactory.GetChatClient"/> with a stub bus, so the method's
/// coverage (and its CRAP score) no longer depends on whether a real model is configured on the build agent.
/// </summary>
[TestFixture]
public class ChatClientFactoryTests
{
    [Test]
    public async Task GetChatClient_WhenStubConfigured_ReturnsTracingClient()
    {
        var factory = new ChatClientFactory(new ConfigBus(Config(null, null, null, useStub: true)));

        var client = await factory.GetChatClient();

        client.ShouldBeOfType<TracingChatClient>();
    }

    [Test]
    public async Task GetChatClient_WhenAzureOpenAiConfigured_ReturnsTracingClient()
    {
        var factory = new ChatClientFactory(new ConfigBus(Config("key", "https://example.invalid/", "model")));

        var client = await factory.GetChatClient();

        client.ShouldBeOfType<TracingChatClient>();
    }

    [Test]
    public async Task GetChatClient_WhenNotConfigured_Throws()
    {
        var factory = new ChatClientFactory(new ConfigBus(Config(null, null, null)));

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => factory.GetChatClient());

        ex.Message.ShouldContain("AI_OpenAI_ApiKey");
    }

    [Test]
    public async Task IsChatClientAvailable_WhenNotConfigured_ReturnsUnavailable()
    {
        var factory = new ChatClientFactory(new ConfigBus(Config(null, null, null)));

        var result = await factory.IsChatClientAvailable();

        result.IsAvailable.ShouldBeFalse();
    }

    private static ChatClientConfig Config(string? key, string? url, string? model, bool useStub = false) =>
        new() { AiOpenAiApiKey = key, AiOpenAiUrl = url, AiOpenAiModel = model, UseStubChatClient = useStub };

    private sealed class ConfigBus(ChatClientConfig config) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            Task.FromResult((TResponse)(object)config);

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => throw new NotSupportedException();
    }
}
