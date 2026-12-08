using System.Text.Json;
using System.Text.Json.Serialization;
using ClearMeasure.Bootcamp.Core.Model.Intake;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Reads the intake parser model's reply (one JSON object, see <see cref="WorkOrderIntakePrompt"/>) into a draft
/// work order, checking the proposed due date with <see cref="IntakeDueDate"/>.
/// </summary>
public static class WorkOrderIntakeReply
{
    private const string DefaultCategory = "General";

    /// <summary>
    /// The draft, or <c>null</c> when the reply is not a JSON object with a title and a description.
    /// </summary>
    public static WorkOrderIntakeDraft? Parse(string? reply, DateOnly today) =>
        ReadJson(JsonObjectText(reply ?? "")) is { IsDraft: true } json ? ToDraft(json, today) : null;

    private static string JsonObjectText(string reply)
    {
        var start = reply.IndexOf('{');
        var length = reply.LastIndexOf('}') - start + 1;
        return start >= 0 && length > 0 ? reply.Substring(start, length) : "";
    }

    private static ReplyJson? ReadJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ReplyJson>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static WorkOrderIntakeDraft ToDraft(ReplyJson json, DateOnly today) =>
        new()
        {
            Title = json.Title!.Trim(),
            Description = json.Description!.Trim(),
            RoomNumber = BlankToNull(json.RoomNumber),
            DueDate = IntakeDueDate.From(json.DueDate, today),
            AssigneeUserName = BlankToNull(json.AssigneeUserName),
            Category = BlankToNull(json.Category) ?? DefaultCategory
        };

    private static string? BlankToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private sealed class ReplyJson
    {
        [JsonPropertyName("title")] public string? Title { get; init; }
        [JsonPropertyName("description")] public string? Description { get; init; }
        [JsonPropertyName("roomNumber")] public string? RoomNumber { get; init; }
        [JsonPropertyName("dueDate")] public string? DueDate { get; init; }
        [JsonPropertyName("assigneeUserName")] public string? AssigneeUserName { get; init; }
        [JsonPropertyName("category")] public string? Category { get; init; }

        public bool IsDraft => !string.IsNullOrWhiteSpace(Title) && !string.IsNullOrWhiteSpace(Description);
    }
}
