using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.Extensions.Options;

// ReSharper disable UnusedMethodReturnValue.Global -- Qodana C6 (#9039): fluent
// IServiceCollection extension-method pattern; chained return value is by design, not always used.
namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Registers ASP.NET Core request timeout policies for API routes matched by <see cref="ApiRoutePolicy.IsRateLimitedPath"/>.
/// </summary>
public static class ApiRequestTimeoutsExtensions
{
    /// <summary>Named policy applied to MVC API controllers when timeouts are enabled.</summary>
    public const string ApiControllersPolicyName = "ApiControllers";

    /// <summary>
    /// Binds <see cref="ApiRequestTimeoutOptions"/>, validates it at startup, and adds request timeout services
    /// plus an API policy when it is enabled with a positive timeout.
    /// </summary>
    public static IServiceCollection AddApiRequestTimeouts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiRequestTimeoutOptions>()
            .Bind(configuration.GetSection(ApiRequestTimeoutOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddRequestTimeouts();
        services.AddSingleton<IConfigureOptions<RequestTimeoutOptions>, ConfigureApiRequestTimeoutPolicyOptions>();
        return services;
    }

    private sealed class ConfigureApiRequestTimeoutPolicyOptions : IConfigureOptions<RequestTimeoutOptions>
    {
        private readonly IOptions<ApiRequestTimeoutOptions> _apiOptions;

        // ReSharper disable once ConvertToPrimaryConstructor -- epic guardrail: no mass primary-constructor conversion
        public ConfigureApiRequestTimeoutPolicyOptions(IOptions<ApiRequestTimeoutOptions> apiOptions)
        {
            _apiOptions = apiOptions;
        }

        public void Configure(RequestTimeoutOptions options)
        {
            var api = _apiOptions.Value;
            if (!api.Enabled || api.TimeoutSeconds <= 0)
            {
                return;
            }

            var timeout = TimeSpan.FromSeconds(api.TimeoutSeconds);
            options.AddPolicy(
                ApiControllersPolicyName,
                new RequestTimeoutPolicy
                {
                    Timeout = timeout,
                    TimeoutStatusCode = StatusCodes.Status504GatewayTimeout
                });
        }
    }
}
