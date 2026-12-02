using System.Net.Http.Json;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.AspNetCore.Components.Authorization;

namespace ClearMeasure.Bootcamp.UI.Client;

public class PublisherGateway(
    HttpClient httpClient,
    IConfiguration? configuration = null,
    AuthenticationStateProvider? authenticationState = null) : IPublisherGateway
{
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
        // Construct then assign Content so a Content factory throw cannot skip Dispose
        // (Qodana UsingStatementResourceInitialization).
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiRelativeUrl);
        request.Content = JsonContent.Create(message);
        var key = configuration?["ApiKeyAuthentication:ValidationKey"];
        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.TryAddWithoutValidation(ApiKeyConstants.HeaderName, key.Trim());
        }

        await AddSignedInUserAsync(request);

        using var result = await httpClient.SendAsync(request);
        var json = await result.Content.ReadAsStringAsync();
        if (!result.IsSuccessStatusCode)
        {
            // Response bodies can carry internal detail; surface status only to the UI.
            throw new InvalidOperationException(
                $"Remoting call failed ({(int)result.StatusCode} {result.ReasonPhrase}).");
        }

        return JsonSerializer.Deserialize<WebServiceMessage>(json);
    }

    /// <summary>Tells the server who is signed in so it evaluates feature flags for that user.</summary>
    private async Task AddSignedInUserAsync(HttpRequestMessage request)
    {
        var state = authenticationState is null ? null : await authenticationState.GetAuthenticationStateAsync();
        var userName = state?.User.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(userName))
        {
            request.Headers.TryAddWithoutValidation(FeatureFlagUserHeader.Name, FeatureFlagUserHeader.Encode(userName));
        }
    }
}
