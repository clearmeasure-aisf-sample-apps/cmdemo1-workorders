using Azure;
using Azure.AI.OpenAI;
using ClearMeasure.Bootcamp.Core;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace ClearMeasure.Bootcamp.LlmGateway;

public class ChatClientFactory(IBus bus)
{
    private const string DefaultIntakeModel = "workorder-intake-270m";

    /// <summary>
    /// Returns whether chat client configuration is present and usable.
    /// Virtual for unit-test stubs of dependent health checks.
    /// </summary>
    public virtual async Task<ChatClientAvailabilityResult> IsChatClientAvailable()
    {
        var config = await bus.Send(new ChatClientConfigQuery());
        return ChatClientConfigValidator.Validate(config);
    }

    /// <summary>
    /// Builds a tracing-wrapped chat client: stub when configured for pool slots, otherwise Azure OpenAI.
    /// Virtual for unit-test stubs of dependent health checks.
    /// </summary>
    public virtual async Task<IChatClient> GetChatClient()
    {
        var config = await bus.Send(new ChatClientConfigQuery());
        return new TracingChatClient(BuildInnerClient(config));
    }

    /// <summary>
    /// Builds a tracing-wrapped client for the intake parser's model server, or <c>null</c> when
    /// <c>AI_Intake_Url</c> or <c>AI_Intake_ApiKey</c> is not configured.
    /// Virtual for unit-test stubs of the intake query handler.
    /// </summary>
    public virtual async Task<IChatClient?> GetIntakeChatClient()
    {
        var config = await bus.Send(new ChatClientConfigQuery());
        return IsIntakeConfigured(config) ? new TracingChatClient(BuildIntakeChatClient(config)) : null;
    }

    private static bool IsIntakeConfigured(ChatClientConfig config) =>
        !string.IsNullOrWhiteSpace(config.AiIntakeUrl) && !string.IsNullOrWhiteSpace(config.AiIntakeApiKey);

    private static IChatClient BuildIntakeChatClient(ChatClientConfig config)
    {
        var options = new OpenAIClientOptions { Endpoint = new Uri($"{config.AiIntakeUrl!.TrimEnd('/')}/v1") };
        var model = string.IsNullOrWhiteSpace(config.AiIntakeModel) ? DefaultIntakeModel : config.AiIntakeModel;
        return new ChatClient(model, new ApiKeyCredential(config.AiIntakeApiKey!), options).AsIChatClient();
    }

    private static IChatClient BuildInnerClient(ChatClientConfig config)
    {
        EnsureAvailable(config);
        return config.UseStubChatClient
            ? BuildStubChatClient()
            : BuildAzureOpenAiChatClient(config);
    }

    private static void EnsureAvailable(ChatClientConfig config)
    {
        var availability = ChatClientConfigValidator.Validate(config);
        if (!availability.IsAvailable)
        {
            throw new InvalidOperationException(availability.Message);
        }
    }

    private static IChatClient BuildStubChatClient() =>
        new StubChatClient()
            .AsBuilder()
            .UseFunctionInvocation()
            .Build();

    private static IChatClient BuildAzureOpenAiChatClient(ChatClientConfig config)
    {
        var apiKey = config.AiOpenAiApiKey
            ?? throw new InvalidOperationException("AI_OpenAI_ApiKey is not configured.");
        var openAiUrl = config.AiOpenAiUrl
            ?? throw new InvalidOperationException("AI_OpenAI_Url is not configured.");
        var openAiModel = config.AiOpenAiModel
            ?? throw new InvalidOperationException("AI_OpenAI_Model is not configured.");

        var credential = new AzureKeyCredential(apiKey);
        var openAiClient = new AzureOpenAIClient(new Uri(openAiUrl), credential);
        ChatClient chatClient = openAiClient.GetChatClient(openAiModel);
        return chatClient.AsIChatClient()
            .AsBuilder()
            .UseFunctionInvocation()
            .Build();
    }
}
