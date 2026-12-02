using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Services;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

/// <summary>
/// In-memory feature flags for component tests.
/// <see cref="FeatureFlagNames.ShowPriorityBadges"/>, <see cref="FeatureFlagNames.BuildingManagement"/>,
/// and <see cref="FeatureFlagNames.VendorManagement"/> default to enabled;
/// <see cref="FeatureFlagNames.EarlyAccessBanner"/> defaults to disabled; any new catalog flag uses its
/// <see cref="FeatureFlagCatalog"/> default unless overridden via <see cref="With"/>.
/// </summary>
public sealed class StubFeatureFlags(
    bool showPriorityBadges = true,
    bool buildingManagement = true,
    bool vendorManagement = true,
    bool earlyAccessBanner = false)
    : IFeatureFlags
{
    private readonly Dictionary<string, bool> _flags = new(StringComparer.Ordinal)
    {
        [FeatureFlagNames.ShowPriorityBadges] = showPriorityBadges,
        [FeatureFlagNames.BuildingManagement] = buildingManagement,
        [FeatureFlagNames.VendorManagement] = vendorManagement,
        [FeatureFlagNames.EarlyAccessBanner] = earlyAccessBanner
    };

    /// <summary>Overrides a single flag value on this stub and returns the stub for chaining.</summary>
    public StubFeatureFlags With(string name, bool enabled)
    {
        _flags[name] = enabled;
        return this;
    }

    /// <inheritdoc />
    public Task<bool> IsEnabledAsync(string name)
    {
        foreach (var required in FeatureFlagCatalog.GetAllRequiredFlags(name))
        {
            if (!IsSingleEnabled(required))
            {
                return Task.FromResult(false);
            }
        }

        return Task.FromResult(true);
    }

    private bool IsSingleEnabled(string name) =>
        _flags.TryGetValue(name, out var enabled) ? enabled : FeatureFlagCatalog.GetDefault(name);
}
