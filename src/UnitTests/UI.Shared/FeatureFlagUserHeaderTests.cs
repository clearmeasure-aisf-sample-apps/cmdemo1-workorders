using ClearMeasure.Bootcamp.UI.Shared;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class FeatureFlagUserHeaderTests
{
    [Test]
    public void Name_Should_BeXFeatureFlagUser()
    {
        FeatureFlagUserHeader.Name.ShouldBe("X-Feature-Flag-User");
    }

    [TestCase("board-view", "board-view")]
    [TestCase("  tlovejoy  ", "tlovejoy")]
    [TestCase("Jos\u00e9 O'Neil", "Jos%C3%A9%20O%27Neil")]
    public void Encode_Should_ProduceAnAsciiHeaderValue_When_UserNameHasUnusualCharacters(string userName, string expected)
    {
        FeatureFlagUserHeader.Encode(userName).ShouldBe(expected);
    }

    [TestCase("board-view", "board-view")]
    [TestCase("Jos%C3%A9%20O%27Neil", "Jos\u00e9 O'Neil")]
    [TestCase("  tlovejoy ", "tlovejoy")]
    public void Decode_Should_ReturnTheUserName_When_HeaderValueIsPresent(string headerValue, string expected)
    {
        FeatureFlagUserHeader.Decode(headerValue).ShouldBe(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Decode_Should_ReturnNull_When_HeaderValueIsBlank(string? headerValue)
    {
        FeatureFlagUserHeader.Decode(headerValue).ShouldBeNull();
    }

    [Test]
    public void Decode_Should_ReturnNull_When_UserNameIsLongerThanAStoredUserName()
    {
        FeatureFlagUserHeader.Decode(new string('a', 101)).ShouldBeNull();
    }
}
