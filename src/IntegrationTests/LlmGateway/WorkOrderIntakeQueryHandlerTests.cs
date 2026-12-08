using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.LlmGateway;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.LlmGateway;

/// <summary>
/// The intake parser end to end over HTTP: the real <see cref="ChatClientFactory"/> client (OpenAI-compatible,
/// <c>{AI_Intake_Url}/v1/chat/completions</c> with a bearer key) against a local stand-in for the llama.cpp server.
/// </summary>
[TestFixture]
public class WorkOrderIntakeQueryHandlerTests
{
    private const string ModelReply =
        """{"title": "Repair Leaking Sink", "description": "The sink in Room 12 is leaking.", "roomNumber": "12", "dueDate": "DUE", "assigneeUserName": "nlarsen", "category": "Plumbing"}""";

    [Test]
    public async Task Handle_ShouldPostThePromptToTheModelServerAndReturnTheDraft()
    {
        using var server = new StubModelServer(HttpStatusCode.OK, ModelReply.Replace("DUE", Tomorrow(), StringComparison.Ordinal));

        var draft = (await NewHandler(server.Url).Handle(new WorkOrderIntakeQuery("Sink in room 12 leaks"), CancellationToken.None)).Draft;

        draft.ShouldNotBeNull();
        draft.Title.ShouldBe("Repair Leaking Sink");
        draft.DueDate.Value.ShouldBe(DateOnly.Parse(Tomorrow(), CultureInfo.InvariantCulture));
        draft.DueDate.NeedsReview.ShouldBeFalse();
        server.LastPath.ShouldBe("/v1/chat/completions");
        server.LastAuthorization.ShouldBe("Bearer intake-key");
        server.LastBody.ShouldContain("You turn a church facility request into a draft work order.");
        server.LastBody.ShouldContain("Request: Sink in room 12 leaks");
    }

    [Test]
    public async Task Handle_WhenTheModelProposesAPastDueDate_FlagsItForReview()
    {
        using var server = new StubModelServer(HttpStatusCode.OK, ModelReply.Replace("DUE", "2001-01-01", StringComparison.Ordinal));

        var draft = (await NewHandler(server.Url).Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldNotBeNull();
        draft.DueDate.Value.ShouldBeNull();
        draft.DueDate.NeedsReview.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenTheModelGivesNoDueDate_ReturnsNoDateWithoutReview()
    {
        using var server = new StubModelServer(HttpStatusCode.OK, ModelReply.Replace("\"DUE\"", "null", StringComparison.Ordinal));

        var draft = (await NewHandler(server.Url).Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldNotBeNull();
        draft.DueDate.Value.ShouldBeNull();
        draft.DueDate.NeedsReview.ShouldBeFalse();
    }

    [TestCase("Sorry, I can't.")]
    [TestCase("{\"title\": 5}")]
    public async Task Handle_WhenTheReplyIsNotADraft_ReturnsNull(string reply)
    {
        using var server = new StubModelServer(HttpStatusCode.OK, reply);

        var draft = (await NewHandler(server.Url).Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenTheModelServerRefusesTheKey_ReturnsNull()
    {
        using var server = new StubModelServer(HttpStatusCode.Unauthorized, "");

        var draft = (await NewHandler(server.Url).Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    [TestCase("https://llm.example.test", "")]
    [TestCase("", "intake-key")]
    public async Task Handle_WhenTheIntakeParserIsNotConfigured_ReturnsNull(string url, string apiKey)
    {
        var handler = NewHandler(url, apiKey);

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenTheRequestIsBlank_ReturnsNull()
    {
        var draft = (await NewHandler("https://llm.example.test").Handle(new WorkOrderIntakeQuery(" "), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    private static string Tomorrow() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, ChurchTimeZone.Chicago).DateTime)
            .AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static WorkOrderIntakeQueryHandler NewHandler(string url, string apiKey = "intake-key") =>
        new(new ChatClientFactory(new StubBus(url, apiKey)), TimeProvider.System,
            NullLogger<WorkOrderIntakeQueryHandler>.Instance);

    private sealed class StubBus(string url, string apiKey) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            Task.FromResult((TResponse)(object)new ChatClientConfig
            {
                AiOpenAiApiKey = null,
                AiOpenAiUrl = null,
                AiOpenAiModel = null,
                AiIntakeUrl = url,
                AiIntakeApiKey = apiKey
            });

        public Task<object?> Send(object request) => Task.FromResult<object?>(null);

        public Task Publish(INotification notification) => Task.CompletedTask;
    }

    /// <summary>Answers one chat completion the way llama-server does, and records the request.</summary>
    private sealed class StubModelServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Task _serving;

        public StubModelServer(HttpStatusCode status, string reply)
        {
            Url = $"http://localhost:{FreePort()}";
            _listener.Prefixes.Add(Url + "/");
            _listener.Start();
            _serving = AnswerOnceAsync(status, reply);
        }

        public string Url { get; }

        public string? LastPath { get; private set; }

        public string? LastAuthorization { get; private set; }

        public string LastBody { get; private set; } = "";

        public void Dispose()
        {
            _listener.Close();
            _serving.Wait(TimeSpan.FromSeconds(5));
        }

        private async Task AnswerOnceAsync(HttpStatusCode status, string reply)
        {
            var context = await _listener.GetContextAsync();
            LastPath = context.Request.Url?.AbsolutePath;
            LastAuthorization = context.Request.Headers["Authorization"];
            using (var reader = new StreamReader(context.Request.InputStream))
            {
                LastBody = await reader.ReadToEndAsync();
            }

            var bytes = Encoding.UTF8.GetBytes(Completion(reply));
            context.Response.StatusCode = (int)status;
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
        }

        private static string Completion(string reply) =>
            JsonSerializer.Serialize(new
            {
                id = "chatcmpl-1",
                @object = "chat.completion",
                created = 1765170000,
                model = "workorder-intake-270m",
                choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content = reply } } },
                usage = new { prompt_tokens = 450, completion_tokens = 60, total_tokens = 510 }
            });

        private static int FreePort()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }
    }
}
