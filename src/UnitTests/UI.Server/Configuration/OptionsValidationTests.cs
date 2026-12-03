using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Server;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using ClearMeasure.Bootcamp.UI.Server.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Configuration;

/// <summary>
/// Verifies the config-tests technique: every bound options type validates at startup.
/// The shipped defaults start a host without throwing, and an out-of-range value throws
/// <see cref="OptionsValidationException"/> naming the offending property.
/// </summary>
public sealed class OptionsValidationTests
{
    /// <summary>Binds an options type to its section with data-annotation validation and startup validation.</summary>
    private static Action<IConfiguration, IServiceCollection> BindAndValidate<TOptions>(string sectionName)
        where TOptions : class
        => (config, services) => services.AddOptions<TOptions>()
            .Bind(config.GetSection(sectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

    /// <summary>Binds an options type to its section with a custom <see cref="IValidateOptions{TOptions}"/> and startup validation.</summary>
    private static Action<IConfiguration, IServiceCollection> RegisterWithValidator<TOptions, TValidator>(string sectionName)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
        => (config, services) =>
        {
            services.AddOptions<TOptions>().Bind(config.GetSection(sectionName)).ValidateOnStart();
            services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
        };

    /// <summary>Registers <see cref="AutoReformatOptions"/> exactly as production does: post-configure from config plus a custom validator.</summary>
    private static Action<IConfiguration, IServiceCollection> RegisterAutoReformat()
        => (_, services) =>
        {
            services.AddOptions<AutoReformatOptions>()
                .PostConfigure<IConfiguration>((options, cfg) =>
                {
                    var section = cfg.GetSection(AutoReformatOptions.SectionName);
                    options.PollInterval = TimeSpan.FromSeconds(section.GetValue("PollIntervalSeconds", 5));
                    options.ErrorRetryDelay = TimeSpan.FromSeconds(section.GetValue("ErrorRetryDelaySeconds", 30));
                    options.Disabled = AutoReformatAgentService.IsDisabled(cfg);
                })
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<AutoReformatOptions>, AutoReformatOptionsValidator>();
        };

    /// <summary>Valid AutoReformat config so the defaults case exercises the validator's pass path.</summary>
    private static IReadOnlyDictionary<string, string?> AutoReformatDefaults() =>
        new Dictionary<string, string?>
        {
            [AutoReformatOptions.SectionName + ":PollIntervalSeconds"] = "5",
            [AutoReformatOptions.SectionName + ":ErrorRetryDelaySeconds"] = "30",
        };

    /// <summary>Defaults for every bound section start the host without throwing.</summary>
    [Test]
    public async Task DefaultsShouldValidate()
    {
        IReadOnlyDictionary<string, string?> empty = new Dictionary<string, string?>();
        var tasks = new[]
        {
            ConfigTestHost.StartAsync(empty, BindAndValidate<ApiRateLimitingOptions>(ApiRateLimitingOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<LlmRequestThrottleOptions>(LlmRequestThrottleOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<ApiRequestTimeoutOptions>(ApiRequestTimeoutOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<RequestBodyBufferingOptions>(RequestBodyBufferingOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<RequestDecompressionBombGuardOptions>(RequestDecompressionBombGuardOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<CsvImportRowLimitOptions>(CsvImportRowLimitOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<IdempotencyOptions>(IdempotencyOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<ApiKeyAuthenticationOptions>(ApiKeyAuthenticationOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, BindAndValidate<ServerCorsOptions>(ServerCorsOptions.SectionName)),
            ConfigTestHost.StartAsync(empty, RegisterWithValidator<LlmHealthCheckOptions, LlmHealthCheckOptionsValidator>("LlmHealthCheck")),
            ConfigTestHost.StartAsync(AutoReformatDefaults(), RegisterAutoReformat()),
        };
        var exceptions = await Task.WhenAll(tasks);
        exceptions.Count(e => e is not null).ShouldBe(0);
    }

    /// <summary>Each Range-guarded numeric property, set to 0, throws naming that property.</summary>
    [TestCaseSource(nameof(InvalidNumericCases))]
    public async Task InvalidNumericShouldThrowNamingProperty(
        Action<IConfiguration, IServiceCollection> register, string key, string expectedProperty)
    {
        var exception = await ConfigTestHost.StartAsync(new Dictionary<string, string?> { [key] = "0" }, register);
        exception.ShouldNotBeNull();
        exception.Message.ShouldContain(expectedProperty);
    }

    /// <summary>One case per Range-guarded numeric property: the registration, the config key, and the property name.</summary>
    private static IEnumerable<object[]> InvalidNumericCases() =>
    [
        [BindAndValidate<ApiRateLimitingOptions>(ApiRateLimitingOptions.SectionName), "ApiRateLimiting:PermitLimit", nameof(ApiRateLimitingOptions.PermitLimit)],
        [BindAndValidate<LlmRequestThrottleOptions>(LlmRequestThrottleOptions.SectionName), "LlmRequestThrottle:MaxPromptChars", nameof(LlmRequestThrottleOptions.MaxPromptChars)],
        [BindAndValidate<RequestBodyBufferingOptions>(RequestBodyBufferingOptions.SectionName), "RequestBodyBuffering:BufferThreshold", nameof(RequestBodyBufferingOptions.BufferThreshold)],
        [BindAndValidate<RequestDecompressionBombGuardOptions>(RequestDecompressionBombGuardOptions.SectionName), "RequestDecompressionBombGuard:MaxDecompressedBytes", nameof(RequestDecompressionBombGuardOptions.MaxDecompressedBytes)],
        [BindAndValidate<CsvImportRowLimitOptions>(CsvImportRowLimitOptions.SectionName), "CsvImportRowLimit:MaxRows", nameof(CsvImportRowLimitOptions.MaxRows)],
        [BindAndValidate<IdempotencyOptions>(IdempotencyOptions.SectionName), "Idempotency:CacheEntrySeconds", nameof(IdempotencyOptions.CacheEntrySeconds)],
    ];

    /// <summary>A zero CacheDuration in LlmHealthCheckOptions throws naming CacheDuration.</summary>
    [Test]
    public async Task LlmHealthCheckZeroDurationShouldThrowNamingProperty()
    {
        var exception = await ConfigTestHost.StartAsync(
            new Dictionary<string, string?> { ["LlmHealthCheck:CacheDuration"] = "00:00:00" },
            RegisterWithValidator<LlmHealthCheckOptions, LlmHealthCheckOptionsValidator>("LlmHealthCheck"));
        exception.ShouldNotBeNull();
        exception.Message.ShouldContain(nameof(LlmHealthCheckOptions.CacheDuration));
    }

    /// <summary>A zero PollInterval in AutoReformatOptions throws naming PollInterval.</summary>
    [Test]
    public async Task AutoReformatZeroPollIntervalShouldThrowNamingProperty()
    {
        var exception = await ConfigTestHost.StartAsync(
            new Dictionary<string, string?> { [AutoReformatOptions.SectionName + ":PollIntervalSeconds"] = "0" },
            RegisterAutoReformat());
        exception.ShouldNotBeNull();
        exception.Message.ShouldContain(nameof(AutoReformatOptions.PollInterval));
    }

    /// <summary>A zero ErrorRetryDelay in AutoReformatOptions throws naming ErrorRetryDelay.</summary>
    [Test]
    public async Task AutoReformatZeroErrorRetryDelayShouldThrowNamingProperty()
    {
        var exception = await ConfigTestHost.StartAsync(
            new Dictionary<string, string?> { [AutoReformatOptions.SectionName + ":ErrorRetryDelaySeconds"] = "0" },
            RegisterAutoReformat());
        exception.ShouldNotBeNull();
        exception.Message.ShouldContain(nameof(AutoReformatOptions.ErrorRetryDelay));
    }
}
