using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.FeatureFlags;

[TestFixture]
public class FeatureFlagDefinitionTests
{
    [Test]
    public void ShouldStoreKeyDefaultAndDependencies_When_Constructed()
    {
        var definition = new FeatureFlagDefinition("work-order-chat", true, "ai-assistant");

        definition.Key.ShouldBe("work-order-chat");
        definition.DefaultEnabled.ShouldBeTrue();
        definition.Dependencies.ShouldBe(["ai-assistant"]);
    }
}
