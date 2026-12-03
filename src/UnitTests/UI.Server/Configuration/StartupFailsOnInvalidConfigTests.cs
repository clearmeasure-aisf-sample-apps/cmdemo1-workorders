using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Configuration;

/// <summary>
/// Proves an invalid config value makes host startup throw <see cref="OptionsValidationException"/>,
/// naming the offending property, rather than failing on a live request.
/// </summary>
public sealed class StartupFailsOnInvalidConfigTests
{
    /// <summary>Starting the host with ApiRateLimiting:PermitLimit=0 throws OptionsValidationException naming PermitLimit.</summary>
    [Test]
    public async Task InvalidPermitLimitShouldFailStartup()
    {
        Action<IConfiguration, IServiceCollection> register = (config, services) =>
        {
            services.AddOptions<ApiRateLimitingOptions>()
                .Bind(config.GetSection(ApiRateLimitingOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        };
        var exception = await ConfigTestHost.StartAsync(new Dictionary<string, string?> { ["ApiRateLimiting:PermitLimit"] = "0" }, register);
        exception.ShouldNotBeNull();
        exception!.Message.ShouldContain(nameof(ApiRateLimitingOptions.PermitLimit));
    }
}
