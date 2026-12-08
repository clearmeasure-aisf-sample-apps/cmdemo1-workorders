using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.Core.Messaging;
using MediatR;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.LlmGateway;

[TestFixture]
public class WorkOrderIntakeQueryHandlerTests
{
    private const string ModelReply =
        """{"title": "Repair Leaking Sink", "description": "The sink in Room 12 is leaking.", "roomNumber": "12", "dueDate": "2026-12-11", "assigneeUserName": null, "category": "Plumbing"}""";

    [Test]
    public async Task Handle_ShouldReturnTheDraftResolvedAgainstTodaysChurchDate()
    {
        var model = new StubIntakeModel(ModelReply);
        var handler = NewHandler(new StubIntakeChatClientFactory(model));

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("Sink in room 12 leaks, fix by Friday"), CancellationToken.None)).Draft;

        draft.ShouldNotBeNull();
        draft.Title.ShouldBe("Repair Leaking Sink");
        draft.DueDate.Value.ShouldBe(new DateOnly(2026, 12, 11));
        model.LastMessages![1].Text.ShouldBe("Today: 2026-12-07 (Monday)\nRequest: Sink in room 12 leaks, fix by Friday");
        model.LastOptions!.Temperature.ShouldBe(0f);
    }

    [Test]
    public async Task Handle_AvailableQuery_WhenTheParserIsConfigured_ReturnsTrue()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(new StubIntakeModel(ModelReply)));

        var available = await Available(handler);

        available.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_AvailableQuery_WhenTheParserIsNotConfigured_ReturnsFalse()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(null));

        var available = await Available(handler);

        available.ShouldBeFalse();
    }

    private static Task<bool> Available(WorkOrderIntakeQueryHandler handler) =>
        ((IRequestHandler<WorkOrderIntakeAvailableQuery, bool>)handler)
        .Handle(new WorkOrderIntakeAvailableQuery(), CancellationToken.None);

    [Test]
    public async Task Handle_WhenIntakeParserIsNotConfigured_ReturnsNull()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(null));

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenRequestIsBlank_ReturnsNullWithoutCallingTheModel()
    {
        var model = new StubIntakeModel(ModelReply);
        var handler = NewHandler(new StubIntakeChatClientFactory(model));

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("   "), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
        model.LastMessages.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenRequestIsLongerThanTheLimit_ReturnsNullWithoutCallingTheModel()
    {
        var model = new StubIntakeModel(ModelReply);
        var handler = NewHandler(new StubIntakeChatClientFactory(model));
        var tooLong = new string('x', WorkOrderIntakeQueryHandler.MaxRequestChars + 1);

        var draft = (await handler.Handle(new WorkOrderIntakeQuery(tooLong), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
        model.LastMessages.ShouldBeNull();
    }

    [Test]
    public async Task Handle_Result_SurvivesTheSingleApiEnvelope()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(new StubIntakeModel(ModelReply)));
        var result = await handler.Handle(new WorkOrderIntakeQuery("Sink in room 12 leaks"), CancellationToken.None);

        var received = new WebServiceMessage(result).GetBodyObject().ShouldBeOfType<WorkOrderIntakeResult>();

        received.Draft.ShouldNotBeNull().DueDate.Value.ShouldBe(new DateOnly(2026, 12, 11));
        received.Draft.Title.ShouldBe("Repair Leaking Sink");
    }

    [Test]
    public void Result_WithNoDraft_SurvivesTheSingleApiEnvelope()
    {
        var received = new WebServiceMessage(new WorkOrderIntakeResult(null)).GetBodyObject();

        received.ShouldBeOfType<WorkOrderIntakeResult>().Draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenReplyIsNotJson_ReturnsNull()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(new StubIntakeModel("Sorry, I can't.")));

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenModelServerDoesNotAnswer_ReturnsNull()
    {
        var model = new StubIntakeModel(new HttpRequestException("503 Service Unavailable"));
        var handler = NewHandler(new StubIntakeChatClientFactory(model));

        var draft = (await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None)).Draft;

        draft.ShouldBeNull();
    }

    private static WorkOrderIntakeQueryHandler NewHandler(ChatClientFactory factory) =>
        new(factory, ChurchClock.NoonUtcOn(2026, 12, 7), NullLogger<WorkOrderIntakeQueryHandler>.Instance);

    private sealed class StubIntakeChatClientFactory(IChatClient? client) : ChatClientFactory(null!)
    {
        public override Task<IChatClient?> GetIntakeChatClient() => Task.FromResult(client);
    }

    private sealed class StubIntakeModel : IChatClient
    {
        private readonly string? _reply;
        private readonly Exception? _failure;

        public StubIntakeModel(string reply) => _reply = reply;

        public StubIntakeModel(Exception failure) => _failure = failure;

        public List<ChatMessage>? LastMessages { get; private set; }

        public ChatOptions? LastOptions { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            LastMessages = messages.ToList();
            LastOptions = options;
            return _failure is null
                ? Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, _reply)))
                : Task.FromException<ChatResponse>(_failure);
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
