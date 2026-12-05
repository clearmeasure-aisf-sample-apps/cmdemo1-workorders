using System.Security.Cryptography;
using System.Text;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core;

[TestFixture]
public class ExperimentAssignmentTests
{
    private static readonly Dictionary<int, string> ParityToVariant = new()
    {
        [0] = ExperimentAssignment.VariantA,
        [1] = ExperimentAssignment.VariantB
    };

    [TestCase("ab-assign-picker", "jpalermo")]
    [TestCase("ab-assign-picker", "fulfiller-1")]
    [TestCase("ab-assign-picker", "")]
    [TestCase("", "someone")]
    public void Variant_Should_MatchFirstHashByteParity(string experimentKey, string userName)
    {
        var expected = ExpectedVariant(experimentKey, userName);

        ExperimentAssignment.Variant(experimentKey, userName).ShouldBe(expected);
    }

    [Test]
    public void Variant_Should_ReturnAOrB()
    {
        ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, "anyone").ShouldBeOneOf(
            ExperimentAssignment.VariantA, ExperimentAssignment.VariantB);
    }

    [Test]
    public void Variant_Should_BeStable_AcrossRepeatedCalls()
    {
        var expected = ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, "jpalermo");
        var variants = Enumerable.Range(0, 50).Select(_ => ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, "jpalermo"));

        variants.ShouldAllBe(variant => variant == expected);
    }

    [Test]
    public void Variant_Should_ContainBothVariants_OverHundredUsers()
    {
        var variants = Enumerable.Range(0, 100)
            .Select(index => ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, $"user-{index}"));

        variants.Distinct().Count().ShouldBe(2);
    }

    [Test]
    public void Variant_Should_DifferForDifferentExperimentKeys()
    {
        // exp-0 and exp-1 hash to different first-byte parities for the same user.
        var variants = new[] { "exp-0", "exp-1" }
            .Select(key => ExperimentAssignment.Variant(key, "jpalermo"));

        variants.Distinct().Count().ShouldBe(2);
    }

    [Test]
    public void Variant_Should_BeBalanced_OverOneThousandUsers()
    {
        var countA = Enumerable.Range(0, 1000)
            .Select(index => ExperimentAssignment.Variant(FeatureFlagNames.AbAssignPicker, $"user-{index:0000}"))
            .Count(variant => variant == ExperimentAssignment.VariantA);

        countA.ShouldBeInRange(450, 550);
    }

    private static string ExpectedVariant(string experimentKey, string userName)
    {
        var firstByte = SHA256.HashData(Encoding.UTF8.GetBytes($"{experimentKey}:{userName}"))[0];
        return ParityToVariant[firstByte % 2];
    }
}
