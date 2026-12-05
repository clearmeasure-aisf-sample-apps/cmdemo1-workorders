using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.LlmGateway;

public class TranslationService(
    ChatClientFactory chatClientFactory,
    IFeatureFlagEvaluator? featureFlags = null,
    ILogger<TranslationService>? logger = null) : ITranslationService
{
    public async Task<string> TranslateAsync(string text, string targetLanguageCode)
    {
        if (TranslationGuard.ShouldReturnOriginal(text, targetLanguageCode)
            || await TryGetChatClientAsync() is not { } chatClient)
        {
            return text;
        }

        var response = await chatClient.GetResponseAsync(TranslationPrompt(text, targetLanguageCode));
        var translatedText = response.Text.Trim();
        return string.IsNullOrWhiteSpace(translatedText) ? text : translatedText;
    }

    /// <summary>The chat client, or <c>null</c> when translation is disabled or unavailable: translation then returns original text.</summary>
    private async Task<IChatClient?> TryGetChatClientAsync() =>
        await IsTranslationEnabledAsync() ? await FetchChatClientAsync() : null;

    private async Task<IChatClient?> FetchChatClientAsync()
    {
        try
        {
            return await chatClientFactory.GetChatClient();
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Failed to fetch chat client");
            return null;
        }
    }

    private async Task<bool> IsTranslationEnabledAsync() =>
        featureFlags is null || await AreTranslationFlagsEnabledAsync(featureFlags);

    private static async Task<bool> AreTranslationFlagsEnabledAsync(IFeatureFlagEvaluator evaluator) =>
        await evaluator.IsEnabledAsync(FeatureFlagNames.AiAssistant)
        && await evaluator.IsEnabledAsync(FeatureFlagNames.AiTranslation);

    private static List<ChatMessage> TranslationPrompt(string text, string targetLanguageCode) =>
    [
        new(ChatRole.System,
            $"Translate the following text into the language identified by BCP 47 code '{targetLanguageCode}'. Return ONLY the translated text, nothing else."),
        new(ChatRole.User, text)
    ];
}
