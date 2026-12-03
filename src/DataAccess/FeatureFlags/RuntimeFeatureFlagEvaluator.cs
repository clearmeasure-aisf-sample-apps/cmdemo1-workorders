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
/// Octopus rules target a user through the evaluation context: the username is the targeting key and the
/// <c>username</c> attribute. It is the explicit user a caller passes, else the current request's user from
/// <see cref="IFeatureFlagUserAccessor"/>, else none (no targeting key, no attribute). Nothing is cached per user.
/// </summary>
public sealed class RuntimeFeatureFlagEvaluator : IFeatureFlagEvaluator
{
    /// <summary>Configuration key holding the Octopus Feature Toggles client identifier.</summary>
    public const string ClientIdentifierKey = "Octopus:FeatureFlags:ClientIdentifier";

    /// <summary>Configuration section holding per-flag fallback values.</summary>
    private const string ConfigurationSectionName = "FeatureFlags";

    private const string ProductName = "ChurchBulletin";

    private readonly IConfiguration _configuration;
    private readonly IFeatureFlagUserAccessor? _userAccessor;
    private readonly Lazy<Task<IFeatureClient?>> _client;

    /// <summary>
    /// Uses the Octopus OpenFeature provider when <see cref="ClientIdentifierKey"/> is configured.
    /// <paramref name="userAccessor"/> supplies the current request's user when a caller passes none; without it
    /// (or outside a request) flags evaluate without a user.
    /// </summary>
    public RuntimeFeatureFlagEvaluator(
        IConfiguration configuration,
        ILoggerFactory loggerFactory,
        IFeatureFlagUserAccessor? userAccessor = null)
        : this(configuration, loggerFactory, clientIdentifier => new OctopusFeatureProvider(
            new OctopusFeatureConfiguration(clientIdentifier, new ProductMetadata(ProductName))
            {
                LoggerFactory = loggerFactory
            }), userAccessor)
    {
    }

    /// <summary>Builds the OpenFeature provider with <paramref name="createProvider"/> instead of Octopus.</summary>
    // ReSharper disable once ConvertToPrimaryConstructor -- epic guardrail: no mass primary-constructor conversion
    internal RuntimeFeatureFlagEvaluator(
        IConfiguration configuration,
        ILoggerFactory loggerFactory,
        Func<string, FeatureProvider> createProvider,
        IFeatureFlagUserAccessor? userAccessor = null)
    {
        _configuration = configuration;
        _userAccessor = userAccessor;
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
        var targetUser = string.IsNullOrWhiteSpace(userName) ? _userAccessor?.UserName : userName;
        foreach (var required in FeatureFlagCatalog.GetAllRequiredFlags(featureName))
        {
            if (!await EvaluateSingleAsync(required, targetUser, cancellationToken).ConfigureAwait(false))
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
        var openFeature = await EvaluateOpenFeatureAsync(featureName, userName, cancellationToken).ConfigureAwait(false);
        return openFeature ?? TryReadConfiguredValue(featureName) ?? FeatureFlagCatalog.GetDefault(featureName);
    }

    private async Task<bool?> EvaluateOpenFeatureAsync(
        string featureName,
        string? userName,
        CancellationToken cancellationToken)
    {
        var client = await _client.Value.ConfigureAwait(false);
        if (client is null)
        {
            return null;
        }

        return await TryEvaluateOpenFeatureAsync(client, featureName, userName, cancellationToken).ConfigureAwait(false);
    }

    private static Task<bool?> TryEvaluateOpenFeatureAsync(
        IFeatureClient client,
        string featureName,
        string? userName,
        CancellationToken cancellationToken)
    {
        var context = new OpenFeatureEvaluationRequest(
            client,
            FeatureFlagCatalog.GetDefault(featureName),
            TargetingContext(userName),
            OpenFeatureKeys(featureName));
        return EvaluateKeyAtAsync(context, 0, cancellationToken);
    }

    private static async Task<bool?> EvaluateKeyAtAsync(
        OpenFeatureEvaluationRequest request,
        int index,
        CancellationToken cancellationToken)
    {
        if (index >= request.Keys.Length)
        {
            return null;
        }

        var result = await TryEvaluateSingleKeyAsync(request, index, cancellationToken).ConfigureAwait(false);
        return result ?? await EvaluateNextKeyAsync(request, index + 1, cancellationToken).ConfigureAwait(false);
    }

    private static Task<bool?> EvaluateNextKeyAsync(
        OpenFeatureEvaluationRequest request,
        int nextIndex,
        CancellationToken cancellationToken) =>
        EvaluateKeyAtAsync(request, nextIndex, cancellationToken);

    private static async Task<bool?> TryEvaluateSingleKeyAsync(
        OpenFeatureEvaluationRequest request,
        int index,
        CancellationToken cancellationToken)
    {
        var details = await request.Client
            .GetBooleanDetailsAsync(request.Keys[index], request.DefaultValue, context: request.Context, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return details.ErrorType == ErrorType.None ? details.Value : null;
    }

    private sealed record OpenFeatureEvaluationRequest(
        IFeatureClient Client,
        bool DefaultValue,
        EvaluationContext Context,
        string[] Keys);

    private bool? TryReadConfiguredValue(string featureName) =>
        _configuration is IConfigurationRoot root
            ? TryReadFromProviders(root, featureName)
            : TryReadFromSection(_configuration, featureName);

    private static bool? TryReadFromProviders(IConfigurationRoot root, string featureName)
    {
        var keys = ConfigurationKeys(featureName);
        return root.Providers.Reverse()
            .Select(provider => TryReadFromProvider(provider, keys))
            .FirstOrDefault(value => value.HasValue);
    }

    private static bool? TryReadFromProvider(IConfigurationProvider provider, string[] keys) =>
        keys.Select(key => TryReadProviderKey(provider, key))
            .FirstOrDefault(value => value.HasValue);

    private static bool? TryReadProviderKey(IConfigurationProvider provider, string key) =>
        provider.TryGet($"{ConfigurationSectionName}:{key}", out var raw)
            ? ParseConfiguredBoolean(raw)
            : null;

    private static bool? TryReadFromSection(IConfiguration configuration, string featureName) =>
        ConfigurationKeys(featureName)
            .Select(key => ParseConfiguredBoolean(configuration[$"{ConfigurationSectionName}:{key}"]))
            .FirstOrDefault(value => value.HasValue);

    private static bool? ParseConfiguredBoolean(string? raw) =>
        raw is null ? null : ParseNonNullBoolean(raw);

    private static bool ParseNonNullBoolean(string raw) =>
        bool.TryParse(raw, out var enabled) && enabled;

    private static string[] ConfigurationKeys(string featureName)
    {
        var kebab = FeatureFlagCatalog.ToKebabCase(featureName);
        var keys = new List<string>(3) { featureName };
        AddIfMissing(keys, kebab);
        if (kebab.Contains('-'))
        {
            AddIfMissing(keys, FeatureFlagCatalog.ToPascalCase(kebab));
        }

        return [.. keys];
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
    internal static string[] OpenFeatureKeys(string featureName)
    {
        var kebab = FeatureFlagCatalog.ToKebabCase(featureName);
        var compact = kebab.Replace("-", string.Empty, StringComparison.Ordinal);
        var pascal = kebab.Contains('-') ? FeatureFlagCatalog.ToPascalCase(kebab) : featureName;
        var keys = new List<string>(4) { kebab };
        AddIfMissing(keys, compact);
        AddIfMissing(keys, pascal);
        AddIfMissing(keys, featureName);
        return [.. keys];
    }

    private static void AddIfMissing(List<string> keys, string candidate)
    {
        if (!keys.Contains(candidate, StringComparer.Ordinal))
        {
            keys.Add(candidate);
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
