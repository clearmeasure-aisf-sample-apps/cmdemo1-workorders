using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using Microsoft.Extensions.Configuration;

namespace ClearMeasure.Bootcamp.UI.Shared.Remoting;

/// <summary>
/// Posts <see cref="WebServiceMessage"/> envelopes to the single-API endpoint with API key,
/// feature-flag user header, and bounded 429 retry handling.
/// </summary>
public class PublisherGateway(
    HttpClient httpClient,
    IConfiguration? configuration = null,
    Func<string?>? getSignedInUserName = null) : IPublisherGateway
{
    /// <summary>Posts made for one message at most: the first, and up to three more after a 429.</summary>
    public const int MaxAttempts = 4;

    private readonly Func<string?> _signedInUserName = getSignedInUserName ?? NobodyIsSignedIn;

    /// <summary>Legacy unversioned URL for the WASM single-API endpoint.</summary>
    public const string ApiRelativeUrl = WebServiceApiRoutes.LegacyRelativeUrl;

    /// <summary>Versioned URL using the current default API version in the path.</summary>
    public const string ApiRelativeUrlV1 = WebServiceApiRoutes.VersionedRelativeUrl;

    /// <inheritdoc />
    public async Task<WebServiceMessage?> Publish(IRemotableRequest request)
    {
        var message = new WebServiceMessage(request);
        return await SendToTopic(message);
    }

    /// <inheritdoc />
    public async Task Publish(IRemotableEvent @event)
    {
        var message = new WebServiceMessage(@event);
        await SendToTopic(message);
    }

    /// <summary>Posts <paramref name="message"/> to the single-API endpoint and deserializes the response.</summary>
    public virtual async Task<WebServiceMessage?> SendToTopic(WebServiceMessage message)
    {
        using var result = await SendRespectingRateLimitAsync(message);
        var json = await result.Content.ReadAsStringAsync();
        if (!result.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Remoting call failed ({(int)result.StatusCode} {result.ReasonPhrase}).");
        }

        return JsonSerializer.Deserialize<WebServiceMessage>(json);
    }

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
