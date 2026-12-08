using ClearMeasure.Bootcamp.LlmGateway;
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

        var draft = await handler.Handle(new WorkOrderIntakeQuery("Sink in room 12 leaks, fix by Friday"), CancellationToken.None);

        draft.ShouldNotBeNull();
        draft.Title.ShouldBe("Repair Leaking Sink");
        draft.DueDate.Value.ShouldBe(new DateOnly(2026, 12, 11));
        model.LastMessages![1].Text.ShouldBe("Today: 2026-12-07 (Monday)\nRequest: Sink in room 12 leaks, fix by Friday");
        model.LastOptions!.Temperature.ShouldBe(0f);
    }

    [Test]
    public async Task Handle_WhenIntakeParserIsNotConfigured_ReturnsNull()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(null));

        var draft = await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None);

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenRequestIsBlank_ReturnsNullWithoutCallingTheModel()
    {
        var model = new StubIntakeModel(ModelReply);
        var handler = NewHandler(new StubIntakeChatClientFactory(model));

        var draft = await handler.Handle(new WorkOrderIntakeQuery("   "), CancellationToken.None);

        draft.ShouldBeNull();
        model.LastMessages.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenReplyIsNotJson_ReturnsNull()
    {
        var handler = NewHandler(new StubIntakeChatClientFactory(new StubIntakeModel("Sorry, I can't.")));

        var draft = await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None);

        draft.ShouldBeNull();
    }

    [Test]
    public async Task Handle_WhenModelServerDoesNotAnswer_ReturnsNull()
    {
        var model = new StubIntakeModel(new HttpRequestException("503 Service Unavailable"));
        var handler = NewHandler(new StubIntakeChatClientFactory(model));

        var draft = await handler.Handle(new WorkOrderIntakeQuery("Sink leaks"), CancellationToken.None);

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
