using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Authentication;

namespace ClearMeasure.Bootcamp.UI.Client;

public class PublisherGateway(
    HttpClient httpClient,
    IConfiguration? configuration = null,
    CustomAuthenticationStateProvider? signedInUser = null) : IPublisherGateway
{
    /// <summary>Posts made for one message at most: the first, and up to three more after a 429.</summary>
    public const int MaxAttempts = 4;

    private readonly Func<string?> _signedInUserName = signedInUser is null ? NobodyIsSignedIn : signedInUser.GetUsername;

    /// <summary>
    /// Legacy unversioned URL for the Blazor WASM single-API endpoint.
    /// </summary>
    public const string ApiRelativeUrl = WebServiceApiRoutes.LegacyRelativeUrl;

    /// <summary>
    /// Versioned URL using the current default API version in the path.
    /// </summary>
    public const string ApiRelativeUrlV1 = WebServiceApiRoutes.VersionedRelativeUrl;

    public async Task<WebServiceMessage?> Publish(IRemotableRequest request)
    {
        var message = new WebServiceMessage(request);
        return await SendToTopic(message);
    }

    public async Task Publish(IRemotableEvent @event)
    {
        var message = new WebServiceMessage(@event);
        await SendToTopic(message);
    }

    public virtual async Task<WebServiceMessage?> SendToTopic(WebServiceMessage message)
    {
        using var result = await SendRespectingRateLimitAsync(message);
        var json = await result.Content.ReadAsStringAsync();
        if (!result.IsSuccessStatusCode)
        {
            // Response bodies can carry internal detail; surface status only to the UI.
            throw new InvalidOperationException(
                $"Remoting call failed ({(int)result.StatusCode} {result.ReasonPhrase}).");
        }

        return JsonSerializer.Deserialize<WebServiceMessage>(json);
    }

    /// <summary>
    /// Posts <paramref name="message"/>; when the server refuses it with 429 before any handler ran, waits and posts it again
    /// (up to <see cref="MaxAttempts"/> posts in all). A page that loads through several calls at once would otherwise throw
    /// out of its first load on a busy minute and stay blank, with nothing to prompt a second try.
    /// </summary>
    private async Task<HttpResponseMessage> SendRespectingRateLimitAsync(WebServiceMessage message)
    {
        var result = await SendOnceAsync(message);
        for (var attempt = 1; attempt < MaxAttempts && result.StatusCode == HttpStatusCode.TooManyRequests; attempt++)
        {
            var wait = RateLimitWait.For(result);
            result.Dispose();
            await WaitBeforeRetryAsync(wait);
            result = await SendOnceAsync(message);
        }

        return result;
    }

    /// <summary>Waits before a refused post is sent again; tests replace it so they do not sleep.</summary>
    protected virtual Task WaitBeforeRetryAsync(TimeSpan wait) => Task.Delay(wait);

    private async Task<HttpResponseMessage> SendOnceAsync(WebServiceMessage message)
    {
        // Construct then assign Content so a Content factory throw cannot skip Dispose
        // (Qodana UsingStatementResourceInitialization).
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiRelativeUrl);
        request.Content = JsonContent.Create(message);
        var key = configuration?["ApiKeyAuthentication:ValidationKey"];
        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.TryAddWithoutValidation(ApiKeyConstants.HeaderName, key.Trim());
        }

        FeatureFlagUserHeader.AddTo(request.Headers, _signedInUserName());

        return await httpClient.SendAsync(request);
    }

    private static string? NobodyIsSignedIn() => null;
}
