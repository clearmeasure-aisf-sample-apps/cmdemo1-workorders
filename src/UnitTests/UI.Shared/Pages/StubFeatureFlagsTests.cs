using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class StubFeatureFlagsTests
{
    [Test]
    public async Task With_Should_OverrideFlagValue_When_Called()
    {
        var stub = new StubFeatureFlags().With(FeatureFlagNames.BuildingManagement, false);

        (await stub.IsEnabledAsync(FeatureFlagNames.BuildingManagement)).ShouldBeFalse();
        (await stub.IsEnabledAsync(FeatureFlagNames.VendorManagement)).ShouldBeTrue();
    }
}
