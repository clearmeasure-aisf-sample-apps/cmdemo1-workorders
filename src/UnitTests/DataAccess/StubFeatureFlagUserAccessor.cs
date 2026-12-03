using ClearMeasure.Bootcamp.Core.FeatureFlags;

namespace ClearMeasure.Bootcamp.UnitTests.DataAccess;

/// <summary>Request user for tests: whatever <see cref="UserName"/> is set to.</summary>
public sealed class StubFeatureFlagUserAccessor : IFeatureFlagUserAccessor
{
    /// <inheritdoc />
    public string? UserName { get; set; }
}
