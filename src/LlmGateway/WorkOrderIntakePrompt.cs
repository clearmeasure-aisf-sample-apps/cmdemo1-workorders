using System.Globalization;
using Microsoft.Extensions.AI;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// The prompt the work-order intake parser model was post-trained on (cmdemo1-workorders #2317): the rules system
/// prompt, word for word, and a user turn with today's church date and the request. The model only parses reliably
/// with this exact text; the employee list is the one it learned.
/// </summary>
public static class WorkOrderIntakePrompt
{
    private static readonly string SystemPrompt = string.Join('\n',
        "You turn a church facility request into a draft work order.",
        "Reply with ONLY one JSON object, no code fences, no extra text, with exactly these keys:",
        "{\"title\": string, \"description\": string, \"roomNumber\": string|null, \"dueDate\": \"YYYY-MM-DD\"|null, \"assigneeUserName\": string|null, \"category\": string}",
        "Rules:",
        "- title: short imperative title in Title Case, e.g. \"Repair Leaking Sink\".",
        "- description: one plain sentence describing the problem and where it is.",
        "- roomNumber: the room number only (e.g. \"12\", \"B4\") or the named place in Title Case (e.g. \"Fellowship Hall\"); null if none given.",
        "- dueDate: resolve against Today. \"today\"/\"ASAP\" = Today; \"tomorrow\" = Today+1; a weekday name (\"by Friday\", \"next Friday\", \"this Friday\") = the first such day after Today; \"before <weekday>\" = the day before that weekday; \"end of the week\" = the first Friday on or after Today; \"end of the month\" = last day of Today's month; \"in N days\" = Today+N; \"within a week\"/\"in a week\" = Today+7; explicit dates as given (in Today's year, or next year if already past). null if no date.",
        "- assigneeUserName: username of the person the requester asks for, from this list, else null:",
        "- jpalermo: Jeffrey Palermo",
        "- sspaniel: Sean Spaniel",
        "- jcuevas: Joe Cuevas",
        "- bsides: Bart Sides",
        "- cklaips: Casey Klaips",
        "- csullivan: Cole Sullivan",
        "- nlarsen: Nick Larsen",
        "- pludecker: Paige Ludecker",
        "- hsimpson: Homer Simpson",
        "- ndoughton: Noah Doughton",
        "- will: Will Perea",
        "- category: one of Plumbing, Electrical, HVAC, Grounds, Cleaning, Carpentry, AV/Tech, Safety, General.");

    /// <summary>Greedy decoding and room for one JSON object: the settings the model was evaluated with.</summary>
    public static ChatOptions Options => new() { Temperature = 0, MaxOutputTokens = 256 };

    /// <summary>The system and user messages for one request, resolved against <paramref name="today"/>.</summary>
    public static List<ChatMessage> Messages(string request, DateOnly today) =>
    [
        new(ChatRole.System, SystemPrompt),
        new(ChatRole.User, string.Create(CultureInfo.InvariantCulture,
            $"Today: {today:yyyy-MM-dd} ({today.DayOfWeek})\nRequest: {request.Trim()}"))
    ];
}
