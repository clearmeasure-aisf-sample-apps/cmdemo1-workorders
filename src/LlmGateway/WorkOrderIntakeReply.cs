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
    public static WorkOrderIntakeDraft? Parse(string? reply, DateOnly today)
    {
        var json = ReadJson(reply);
        if (json is null || string.IsNullOrWhiteSpace(json.Title) || string.IsNullOrWhiteSpace(json.Description))
        {
            return null;
        }

        return new WorkOrderIntakeDraft
        {
            Title = json.Title.Trim(),
            Description = json.Description.Trim(),
            RoomNumber = BlankToNull(json.RoomNumber),
            DueDate = IntakeDueDate.From(json.DueDate, today),
            AssigneeUserName = BlankToNull(json.AssigneeUserName),
            Category = BlankToNull(json.Category) ?? DefaultCategory
        };
    }

    private static ReplyJson? ReadJson(string? reply)
    {
        var start = reply?.IndexOf('{') ?? -1;
        var end = reply?.LastIndexOf('}') ?? -1;
        if (start < 0 || end <= start)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ReplyJson>(reply![start..(end + 1)]);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? BlankToNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private sealed class ReplyJson
    {
        [JsonPropertyName("title")] public string? Title { get; init; }
        [JsonPropertyName("description")] public string? Description { get; init; }
        [JsonPropertyName("roomNumber")] public string? RoomNumber { get; init; }
        [JsonPropertyName("dueDate")] public string? DueDate { get; init; }
        [JsonPropertyName("assigneeUserName")] public string? AssigneeUserName { get; init; }
        [JsonPropertyName("category")] public string? Category { get; init; }
    }
}
