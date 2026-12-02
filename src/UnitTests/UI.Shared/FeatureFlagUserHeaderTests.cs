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
    [TestCase("%20")]
    public void Decode_Should_ReturnNull_When_HeaderValueIsBlank(string? headerValue)
    {
        FeatureFlagUserHeader.Decode(headerValue).ShouldBeNull();
    }

    [Test]
    public void Decode_Should_ReturnNull_When_UserNameIsLongerThanAStoredUserName()
    {
        FeatureFlagUserHeader.Decode(new string('a', 101)).ShouldBeNull();
    }

    [Test]
    public void Decode_Should_ReturnTheUserName_When_UserNameIsExactlyAStoredUserNameLong()
    {
        FeatureFlagUserHeader.Decode(new string('a', 100)).ShouldBe(new string('a', 100));
    }

    [Test]
    public void AddTo_Should_AddTheEncodedUserName_When_UserNameIsGiven()
    {
        using var request = new HttpRequestMessage();

        FeatureFlagUserHeader.AddTo(request.Headers, "board view");

        request.Headers.GetValues(FeatureFlagUserHeader.Name).Single().ShouldBe("board%20view");
    }

    [TestCase(null)]
    [TestCase("  ")]
    public void AddTo_Should_AddNothing_When_UserNameIsBlank(string? userName)
    {
        using var request = new HttpRequestMessage();

        FeatureFlagUserHeader.AddTo(request.Headers, userName);

        request.Headers.Contains(FeatureFlagUserHeader.Name).ShouldBeFalse();
    }
}
