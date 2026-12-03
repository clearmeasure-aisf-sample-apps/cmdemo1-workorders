using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClearMeasure.Bootcamp.UI.Shared.Services;

/// <summary>
/// Sends <see cref="FeatureFlagsQuery"/> once per scope (and refreshes when the signed-in user changes)
/// and answers flag lookups from the result, enforcing parent dependencies. When the query fails, falls
/// back to <see cref="FeatureFlagCatalog.IsDefaultEnabledWithDependencies"/>.
/// </summary>
public sealed class BusFeatureFlags : IFeatureFlags, IFeatureFlagEvaluator, IDisposable
{
    private readonly IBus _bus;
    private readonly ILogger<BusFeatureFlags> _logger;
    private readonly IUserSession? _userSession;
    private Task<IReadOnlyDictionary<string, bool>?>? _flags;

    // ReSharper disable once ConvertToPrimaryConstructor -- subscribes to auth state changes when session is present
    public BusFeatureFlags(
        IBus bus,
        ILogger<BusFeatureFlags>? logger = null,
        IUserSession? userSession = null)
    {
        _bus = bus;
        _logger = ResolveLogger(logger);
        _userSession = userSession;
        SubscribeToSession();
    }

    /// <inheritdoc />
    public async Task<bool> IsEnabledAsync(string name)
    {
        var flags = await (_flags ??= LoadAsync());
        return flags is null
            ? FeatureFlagCatalog.IsDefaultEnabledWithDependencies(name)
            : FeatureFlagCatalog.IsEnabledInMap(flags, name);
    }

    /// <inheritdoc />
    Task<bool> IFeatureFlagEvaluator.IsEnabledAsync(string featureName, CancellationToken cancellationToken) =>
        IsEnabledAsync(featureName);

    /// <inheritdoc />
    Task<bool> IFeatureFlagEvaluator.IsEnabledAsync(
        string featureName,
        string? userName,
        CancellationToken cancellationToken) =>
        IsEnabledAsync(featureName);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_userSession is not null)
        {
            _userSession.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        }
    }

    private void SubscribeToSession()
    {
        if (_userSession is not null)
        {
            _userSession.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }
    }

    private void OnAuthenticationStateChanged() => _flags = null;

    private async Task<IReadOnlyDictionary<string, bool>?> LoadAsync()
    {
        try
        {
            var userName = await ReadCurrentUserNameAsync();
            var result = await _bus.Send(new FeatureFlagsQuery(userName));
            return result.Flags;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       or InvalidOperationException or JsonException)
        {
            _logger.LogWarning(ex, "Feature flags query failed; using catalog defaults.");
            return null;
        }
    }

    private static ILogger<BusFeatureFlags> ResolveLogger(ILogger<BusFeatureFlags>? logger) =>
        logger ?? NullLogger<BusFeatureFlags>.Instance;

    private Task<string?> ReadCurrentUserNameAsync() =>
        _userSession is null ? Task.FromResult<string?>(null) : _userSession.GetCurrentUserNameAsync();
}
