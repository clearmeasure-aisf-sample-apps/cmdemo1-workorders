using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.FeatureFlags;

[TestFixture]
public class FeatureFlagCatalogTests
{
    [Test]
    public void GetDefault_Should_PreserveExistingFlagDefaults()
    {
        FeatureFlagCatalog.GetDefault(FeatureFlagNames.ShowPriorityBadges).ShouldBeTrue();
        FeatureFlagCatalog.GetDefault(FeatureFlagNames.BuildingManagement).ShouldBeFalse();
        FeatureFlagCatalog.GetDefault(FeatureFlagNames.VendorManagement).ShouldBeFalse();
        FeatureFlagCatalog.GetDefault(FeatureFlagNames.EarlyAccessBanner).ShouldBeFalse();
    }

    [Test]
    public void GetDefault_Should_ReturnFalse_When_KeyIsUnknown()
    {
        FeatureFlagCatalog.GetDefault("not-in-catalog").ShouldBeFalse();
    }

    [TestCase("ShowPriorityBadges", "show-priority-badges")]
    [TestCase("BuildingManagement", "building-management")]
    [TestCase("show-priority-badges", "show-priority-badges")]
    [TestCase("lowercase", "lowercase")]
    public void ToKebabCase_Should_NormalizeFlagNames(string input, string expected)
    {
        FeatureFlagCatalog.ToKebabCase(input).ShouldBe(expected);
    }

    [TestCase("building-management", "BuildingManagement")]
    [TestCase("show-priority-badges", "ShowPriorityBadges")]
    [TestCase("ai-assistant", "AiAssistant")]
    [TestCase("lowercase", "Lowercase")]
    public void ToPascalCase_Should_ConvertKebabKeys(string input, string expected)
    {
        FeatureFlagCatalog.ToPascalCase(input).ShouldBe(expected);
    }

    [Test]
    public void GetAllRequiredFlags_Should_ReturnKeyItself_When_NoDependencies()
    {
        FeatureFlagCatalog.GetAllRequiredFlags(FeatureFlagNames.VendorManagement)
            .ShouldBe([FeatureFlagNames.VendorManagement]);
    }

    [Test]
    public void IsDefaultEnabledWithDependencies_Should_MatchGetDefault_When_NoDependencies()
    {
        FeatureFlagCatalog.IsDefaultEnabledWithDependencies(FeatureFlagNames.ShowPriorityBadges).ShouldBeTrue();
        FeatureFlagCatalog.IsDefaultEnabledWithDependencies(FeatureFlagNames.BuildingManagement).ShouldBeFalse();
        FeatureFlagCatalog.IsDefaultEnabledWithDependencies("unknown").ShouldBeFalse();
    }
}
