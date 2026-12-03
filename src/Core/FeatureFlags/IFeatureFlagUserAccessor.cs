namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// The user whose request is being served, so feature flag evaluation can target that user without every caller
/// passing the name. Implementations return null when no user is known (background work, anonymous callers).
/// </summary>
public interface IFeatureFlagUserAccessor
{
    /// <summary>Username of the current request's user (the OpenFeature targeting key), or null.</summary>
    string? UserName { get; }
}
