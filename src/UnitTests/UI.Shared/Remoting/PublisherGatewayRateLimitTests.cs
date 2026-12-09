using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.UI.Shared.Remoting;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Remoting;

[TestFixture]
public class PublisherGatewayRateLimitTests
{
    private static readonly WebServiceMessage Message = new(new Ping { Data = "req" });

    [Test]
    public async Task SendToTopic_When_RefusedThenAccepted_ReturnsTheAcceptedAnswer()
    {
        var handler = new ScriptedHandler(Refused(60), Answered());
        var gateway = new NoSleepGateway(handler);

        var result = await gateway.SendToTopic(Message);

        ((Ping)result!.GetBodyObject()).Data.ShouldBe("answer");
        handler.Posts.ShouldBe(2);
    }

    [Test]
    public async Task SendToTopic_When_Refused_WaitsTheRateLimitWaitBeforePostingAgain()
    {
        var gateway = new NoSleepGateway(new ScriptedHandler(Refused(60), Answered()));

        await gateway.SendToTopic(Message);

        gateway.Waits.ShouldBe([RateLimitWait.Longest]);
    }

    [Test]
    public async Task SendToTopic_When_AlwaysRefused_GivesUpAfterMaxAttemptsWithTheStatus()
    {
        var handler = new ScriptedHandler(Refused(1), Refused(1), Refused(1), Refused(1), Refused(1));
        var gateway = new NoSleepGateway(handler);

        var error = await Should.ThrowAsync<InvalidOperationException>(() => gateway.SendToTopic(Message));

        error.Message.ShouldBe("Remoting call failed (429 Too Many Requests).");
        handler.Posts.ShouldBe(PublisherGateway.MaxAttempts);
    }

    [Test]
    public async Task SendToTopic_When_ServerFails_DoesNotPostAgain()
    {
        var handler = new ScriptedHandler(new HttpResponseMessage(HttpStatusCode.InternalServerError), Answered());
        var gateway = new NoSleepGateway(handler);

        await Should.ThrowAsync<InvalidOperationException>(() => gateway.SendToTopic(Message));

        handler.Posts.ShouldBe(1);
    }

    private static HttpResponseMessage Refused(int retryAfterSeconds)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { ReasonPhrase = "Too Many Requests" };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(retryAfterSeconds));
        return response;
    }

    private static HttpResponseMessage Answered() =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new WebServiceMessage(new Ping { Data = "answer" })))
        };

    private sealed class NoSleepGateway(HttpMessageHandler handler)
        : PublisherGateway(new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") })
    {
        public List<TimeSpan> Waits { get; } = [];

        protected override Task WaitBeforeRetryAsync(TimeSpan wait)
        {
            Waits.Add(wait);
            return Task.CompletedTask;
        }
    }

    private sealed class ScriptedHandler(params HttpResponseMessage[] answers) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _answers = new(answers);

        public int Posts { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Posts++;
            return Task.FromResult(_answers.Dequeue());
        }
    }

    private sealed class Ping : IRemotableRequest
    {
        public string Data { get; init; } = "";
    }
}
