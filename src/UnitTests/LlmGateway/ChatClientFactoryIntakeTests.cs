using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.LlmGateway;
using MediatR;
using Microsoft.Extensions.AI;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

[TestFixture]
public class ChatClientFactoryIntakeTests
{
    [Test]
    public async Task GetIntakeChatClient_WhenUrlAndKeyAreConfigured_ReturnsTracingClientForTheModelServer()
    {
        var factory = new ChatClientFactory(new StubBus("https://llm.example.test/", "key", null));

        var client = await factory.GetIntakeChatClient();

        client.ShouldBeOfType<TracingChatClient>();
        var metadata = client.GetService<ChatClientMetadata>();
        metadata.ShouldNotBeNull();
        metadata.ProviderUri.ShouldBe(new Uri("https://llm.example.test/v1"));
        metadata.DefaultModelId.ShouldBe("workorder-intake-270m");
    }

    [Test]
    public async Task GetIntakeChatClient_WhenModelIsConfigured_UsesThatModel()
    {
        var factory = new ChatClientFactory(new StubBus("https://llm.example.test", "key", "other-model"));

        var client = await factory.GetIntakeChatClient();

        client.ShouldNotBeNull();
        client.GetService<ChatClientMetadata>()!.DefaultModelId.ShouldBe("other-model");
    }

    [TestCase(null, "key")]
    [TestCase("", "key")]
    [TestCase("https://llm.example.test", null)]
    [TestCase("https://llm.example.test", " ")]
    public async Task GetIntakeChatClient_WhenUrlOrKeyIsMissing_ReturnsNull(string? url, string? apiKey)
    {
        var factory = new ChatClientFactory(new StubBus(url, apiKey, null));

        var client = await factory.GetIntakeChatClient();

        client.ShouldBeNull();
    }

    private sealed class StubBus(string? intakeUrl, string? intakeApiKey, string? intakeModel) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            Task.FromResult((TResponse)(object)new ChatClientConfig
            {
                AiOpenAiApiKey = null,
                AiOpenAiUrl = null,
                AiOpenAiModel = null,
                AiIntakeUrl = intakeUrl,
                AiIntakeApiKey = intakeApiKey,
                AiIntakeModel = intakeModel
            });

        public Task<object?> Send(object request) => Task.FromResult<object?>(null);

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}
