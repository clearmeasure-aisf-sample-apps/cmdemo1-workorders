using System.ClientModel;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.Core.Services;
using MediatR;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Sends the request to the intake parser model (the post-trained Gemma 3 270M on the llama.cpp model server) and
/// reads its reply into a draft, resolved against today's church date.
/// </summary>
public class WorkOrderIntakeQueryHandler(
    ChatClientFactory factory,
    TimeProvider timeProvider,
    ILogger<WorkOrderIntakeQueryHandler> logger) : IRequestHandler<WorkOrderIntakeQuery, WorkOrderIntakeDraft?>
{
    /// <inheritdoc />
    public async Task<WorkOrderIntakeDraft?> Handle(WorkOrderIntakeQuery request, CancellationToken cancellationToken)
    {
        var client = string.IsNullOrWhiteSpace(request.Request) ? null : await factory.GetIntakeChatClient();
        return client is null ? null : await ParseAsync(client, request.Request, cancellationToken);
    }

    private async Task<WorkOrderIntakeDraft?> ParseAsync(IChatClient client, string text, CancellationToken cancellationToken)
    {
        var today = ChurchTimeZone.Today(timeProvider);
        var reply = await AskAsync(client, WorkOrderIntakePrompt.Messages(text, today), cancellationToken);
        var draft = WorkOrderIntakeReply.Parse(reply, today);
        LogWhenNotADraft(draft);
        return draft;
    }

    private async Task<string?> AskAsync(IChatClient client, List<ChatMessage> messages, CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetResponseAsync(messages, WorkOrderIntakePrompt.Options, cancellationToken);
            return response.Text;
        }
        catch (Exception ex) when (ex is HttpRequestException or ClientResultException)
        {
            logger.LogWarning(ex, "The intake parser model server did not answer");
            return null;
        }
    }

    private void LogWhenNotADraft(WorkOrderIntakeDraft? draft)
    {
        if (draft is null)
        {
            logger.LogWarning("The intake parser's reply was not a draft work order");
        }
    }
}
