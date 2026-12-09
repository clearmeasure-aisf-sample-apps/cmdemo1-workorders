using System.Net;
using System.Net.Http.Headers;
using ClearMeasure.Bootcamp.UI.Shared.Remoting;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Remoting;

[TestFixture]
public class RateLimitWaitTests
{
    [Test]
    public void For_When_NoRetryAfter_WaitsTheShortest()
    {
        RateLimitWait.For(new HttpResponseMessage(HttpStatusCode.TooManyRequests)).ShouldBe(RateLimitWait.Shortest);
    }

    [TestCase(0, 2)]
    [TestCase(1, 2)]
    [TestCase(5, 5)]
    [TestCase(15, 15)]
    [TestCase(60, 15)]
    public void For_When_RetryAfterIsGiven_WaitsItWithinTheBounds(int askedSeconds, int expectedSeconds)
    {
        var refused = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(askedSeconds));

        RateLimitWait.For(refused).ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }
}
