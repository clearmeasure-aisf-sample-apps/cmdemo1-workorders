using ClearMeasure.Bootcamp.UI.Shared;
using Microsoft.Extensions.Configuration;

namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>Delegating handler adding API key and feature-flag user headers to outgoing remoting requests.</summary>
public sealed class PublisherGatewayHeaderHandler(
    IConfiguration configuration,
    Func<string?> getSignedInUserName) : DelegatingHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var key = configuration["ApiKeyAuthentication:ValidationKey"];
        if (!string.IsNullOrWhiteSpace(key) && !request.Headers.Contains(ApiKeyConstants.HeaderName))
        {
            request.Headers.TryAddWithoutValidation(ApiKeyConstants.HeaderName, key.Trim());
        }

        FeatureFlagUserHeader.AddTo(request.Headers, getSignedInUserName());
        return base.SendAsync(request, cancellationToken);
    }
}
