using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Architecture;

[TestFixture]
public class HttpAllowListTypesTests
{
    [Test]
    public void MasterNames_WhenListed_HasExactlyFortySixEntries()
    {
        HttpAllowListTypes.MasterNames.Count.ShouldBe(46);
    }

    [Test]
    public void MasterNames_WhenListed_AreUniqueAndSorted()
    {
        HttpAllowListTypes.MasterNames.ShouldBe(
            HttpAllowListTypes.MasterNames.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal));
    }
}
