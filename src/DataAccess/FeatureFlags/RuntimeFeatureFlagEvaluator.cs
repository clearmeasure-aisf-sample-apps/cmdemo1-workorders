using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Octopus.OpenFeature.Provider;
using OpenFeature;
using OpenFeature.Constant;
using OpenFeature.Model;

namespace ClearMeasure.Bootcamp.DataAccess.FeatureFlags;

/// <summary>
/// Evaluates feature flags at runtime, checking parent dependencies first and then resolving each flag
/// (first match wins):
/// <list type="number">
/// <item>Octopus Feature Toggles through OpenFeature, when <see cref="ClientIdentifierKey"/> is configured
/// (environment variable <c>Octopus__FeatureFlags__ClientIdentifier</c>). The toggle slug is tried as the
/// kebab-case flag key (<c>building-management</c>), then the compact lowercase Octopus slug
/// (<c>buildingmanagement</c>), then the PascalCase name (<c>BuildingManagement</c>).</item>
/// <item>The <c>FeatureFlags</c> configuration section (<c>FeatureFlags:building-management</c> or legacy
/// <c>FeatureFlags:BuildingManagement</c>).</item>
/// <item>The catalog code default (<see cref="FeatureFlagCatalog.GetDefault"/>).</item>
/// </list>
/// </summary>
public sealed class RuntimeFeatureFlagEvaluator : IFeatureFlagEvaluator
{
    /// <summary>Configuration key holding the Octopus Feature Toggles client identifier.</summary>
    public const string ClientIdentifierKey = "Octopus:FeatureFlags:ClientIdentifier";

    /// <summary>Configuration section holding per-flag fallback values.</summary>
    private const string ConfigurationSectionName = "FeatureFlags";

    private const string ProductName = "ChurchBulletin";

    private readonly IConfiguration _configuration;
    private readonly Lazy<Task<IFeatureClient?>> _client;

    /// <summary>Uses the Octopus OpenFeature provider when <see cref="ClientIdentifierKey"/> is configured.</summary>
    public RuntimeFeatureFlagEvaluator(IConfiguration configuration, ILoggerFactory loggerFactory)
        : this(configuration, loggerFactory, clientIdentifier => new OctopusFeatureProvider(
            new OctopusFeatureConfiguration(clientIdentifier, new ProductMetadata(ProductName))
            {
                LoggerFactory = loggerFactory
            }))
    {
    }

    /// <summary>Builds the OpenFeature provider with <paramref name="createProvider"/> instead of Octopus.</summary>
    // ReSharper disable once ConvertToPrimaryConstructor -- epic guardrail: no mass primary-constructor conversion
    internal RuntimeFeatureFlagEvaluator(
        IConfiguration configuration,
        ILoggerFactory loggerFactory,
        Func<string, FeatureProvider> createProvider)
    {
        _configuration = configuration;
        _client = new Lazy<Task<IFeatureClient?>>(() => CreateClientAsync(
            configuration[ClientIdentifierKey],
            createProvider,
            loggerFactory.CreateLogger<RuntimeFeatureFlagEvaluator>()));
    }

    /// <inheritdoc />
    public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
        IsEnabledAsync(featureName, null, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> IsEnabledAsync(
        string featureName,
        string? userName,
        CancellationToken cancellationToken = default)
    {
        foreach (var required in FeatureFlagCatalog.GetAllRequiredFlags(featureName))
        {
            if (!await EvaluateSingleAsync(required, userName, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
        }

        return true;
    }

    private async Task<bool> EvaluateSingleAsync(
        string featureName,
        string? userName,
        CancellationToken cancellationToken)
    {
        var client = await _client.Value.ConfigureAwait(false);
        if (client is not null && await TryEvaluateOpenFeatureAsync(
                client, featureName, userName, cancellationToken).ConfigureAwait(false) is { } resolved)
        {
            return resolved;
        }

        return TryReadConfiguredValue(featureName) ?? FeatureFlagCatalog.GetDefault(featureName);
    }

    private static async Task<bool?> TryEvaluateOpenFeatureAsync(
        IFeatureClient client,
        string featureName,
        string? userName,
        CancellationToken cancellationToken)
    {
        var defaultValue = FeatureFlagCatalog.GetDefault(featureName);
        var context = TargetingContext(userName);
        foreach (var key in OpenFeatureKeys(featureName))
        {
            var details = await client
                .GetBooleanDetailsAsync(key, defaultValue, context: context, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            if (details.ErrorType == ErrorType.None)
            {
                return details.Value;
            }
        }

        return null;
    }

    private bool? TryReadConfiguredValue(string featureName)
    {
        if (_configuration is IConfigurationRoot root)
        {
            return TryReadFromProviders(root, featureName);
        }

        return TryReadFromSection(_configuration, featureName);
    }

    private static bool? TryReadFromProviders(IConfigurationRoot root, string featureName)
    {
        var keys = ConfigurationKeys(featureName).ToArray();
        foreach (var provider in root.Providers.Reverse())
        {
            if (TryReadFromProvider(provider, keys) is { } resolved)
            {
                return resolved;
            }
        }

        return null;
    }

    private static bool? TryReadFromProvider(IConfigurationProvider provider, string[] keys)
    {
        foreach (var key in keys)
        {
            if (provider.TryGet($"{ConfigurationSectionName}:{key}", out var raw) && raw is not null)
            {
                return bool.TryParse(raw, out var enabled) && enabled;
            }
        }

        return null;
    }

    private static bool? TryReadFromSection(IConfiguration configuration, string featureName)
    {
        foreach (var key in ConfigurationKeys(featureName))
        {
            var raw = configuration[$"{ConfigurationSectionName}:{key}"];
            if (raw is not null)
            {
                return bool.TryParse(raw, out var enabled) && enabled;
            }
        }

        return null;
    }

    private static IEnumerable<string> ConfigurationKeys(string featureName)
    {
        yield return featureName;

        var kebab = FeatureFlagCatalog.ToKebabCase(featureName);
        if (!string.Equals(kebab, featureName, StringComparison.Ordinal))
        {
            yield return kebab;
        }

        if (kebab.Contains('-'))
        {
            var pascal = FeatureFlagCatalog.ToPascalCase(kebab);
            if (!string.Equals(pascal, featureName, StringComparison.Ordinal))
            {
                yield return pascal;
            }
        }
    }

    /// <summary>
    /// The OpenFeature context for the signed-in user: the username as the targeting key and as the
    /// <c>username</c> attribute. An empty context when there is no username.
    /// </summary>
    private static EvaluationContext TargetingContext(string? userName)
    {
        var builder = EvaluationContext.Builder();
        if (!string.IsNullOrWhiteSpace(userName))
        {
            builder = builder.SetTargetingKey(userName).Set("username", userName);
        }

        return builder.Build();
    }

    /// <summary>The OpenFeature keys tried for <paramref name="featureName"/>, in order.</summary>
    internal static IEnumerable<string> OpenFeatureKeys(string featureName)
    {
        var kebab = FeatureFlagCatalog.ToKebabCase(featureName);
        yield return kebab;

        var compact = kebab.Replace("-", string.Empty, StringComparison.Ordinal);
        if (!string.Equals(compact, kebab, StringComparison.Ordinal))
        {
            yield return compact;
        }

        var pascal = kebab.Contains('-') ? FeatureFlagCatalog.ToPascalCase(kebab) : featureName;
        if (!string.Equals(pascal, kebab, StringComparison.Ordinal)
            && !string.Equals(pascal, compact, StringComparison.Ordinal))
        {
            yield return pascal;
        }

        if (!string.Equals(featureName, kebab, StringComparison.Ordinal)
            && !string.Equals(featureName, compact, StringComparison.Ordinal)
            && !string.Equals(featureName, pascal, StringComparison.Ordinal))
        {
            yield return featureName;
        }
    }

    private static async Task<IFeatureClient?> CreateClientAsync(
        string? clientIdentifier,
        Func<string, FeatureProvider> createProvider,
        ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(clientIdentifier))
        {
            return null;
        }

        try
        {
            var domain = $"{ProductName}-{Guid.NewGuid():N}";
            await Api.Instance.SetProviderAsync(domain, createProvider(clientIdentifier.Trim())).ConfigureAwait(false);
            return Api.Instance.GetClient(domain);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Octopus feature toggles are unavailable; using the {Section} configuration section",
                ConfigurationSectionName);
            return null;
        }
    }
}
