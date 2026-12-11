using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Architecture;

[TestFixture]
public class HttpAllowListTypesTests
{
    [Test]
    public void MasterNames_WhenListed_HasExactlyFortySevenEntries()
    {
        HttpAllowListTypes.MasterNames.Count.ShouldBe(47);
    }

    [Test]
    public void MasterNames_WhenListed_AreUniqueAndSorted()
    {
        HttpAllowListTypes.MasterNames.ShouldBe(
            HttpAllowListTypes.MasterNames.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal));
    }
}
