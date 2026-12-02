namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// Runtime metadata for a cataloged feature flag: its kebab-case key, code default when unset, and any
/// parent feature flags that must also be enabled for this flag to evaluate to true.
/// </summary>
public sealed record FeatureFlagDefinition(
    string Key,
    bool DefaultEnabled,
    params string[] Dependencies);
