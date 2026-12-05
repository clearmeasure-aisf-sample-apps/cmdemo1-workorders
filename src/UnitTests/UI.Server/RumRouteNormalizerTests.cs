using ClearMeasure.Bootcamp.UI.Server.Rum;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RumRouteNormalizerTests
{
    [TestCase("/workorder/manage/123", "/workorder/manage/{id}")]
    [TestCase("/workorder/manage/12345678-90ab-cdef-0123-456789abcdef", "/workorder/manage/{id}")]
    [TestCase("/search?view=board&page=2", "/search")]
    [TestCase("/search#top", "/search")]
    [TestCase("/search?view=board#top", "/search")]
    [TestCase("/", "/")]
    [TestCase("/plain/path", "/plain/path")]
    [TestCase("plain/path", "/plain/path")]
    public void Normalize_Should_AnonymizeIdsAndStripQueryFragment(string input, string expected)
    {
        RumRouteNormalizer.Normalize(input).ShouldBe(expected);
    }
}
