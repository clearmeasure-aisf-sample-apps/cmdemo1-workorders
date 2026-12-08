namespace ClearMeasure.Bootcamp.LlmGateway;

public class ChatClientConfig
{
    public required string? AiOpenAiApiKey { get; init; }
    public required string? AiOpenAiUrl { get; init; }
    public required string? AiOpenAiModel { get; init; }

    /// <summary>
    /// When true, <see cref="ChatClientFactory"/> returns <see cref="StubChatClient"/> instead of Azure OpenAI.
    /// True when <c>AI_UseStubChatClient</c> is set or when <c>TestSupport:Enabled</c> (pool slots).
    /// False on tdd (real model), uat, and prod.
    /// </summary>
    public bool UseStubChatClient { get; init; }

    /// <summary>
    /// Base address of the intake parser's OpenAI-compatible model server (<c>AI_Intake_Url</c>, e.g. the TDD
    /// llama.cpp server); empty: no intake parser. Calls go to <c>{AI_Intake_Url}/v1/chat/completions</c>.
    /// </summary>
    public string? AiIntakeUrl { get; init; }

    /// <summary>API key of the intake parser's model server (<c>AI_Intake_ApiKey</c>).</summary>
    public string? AiIntakeApiKey { get; init; }

    /// <summary>Model name sent to the intake parser's server (<c>AI_Intake_Model</c>); its alias when empty.</summary>
    public string? AiIntakeModel { get; init; }
}
