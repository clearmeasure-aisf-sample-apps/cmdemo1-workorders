using ClearMeasure.Bootcamp.Core.Model.Intake;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>What the "describe the problem" box tells the person after one parse: what happened and how long it took.</summary>
/// <param name="Message">The sentence shown: what was filled, what needs review, or that nothing could be read.</param>
/// <param name="LatencyText">The parse time, e.g. "0.8 s".</param>
public sealed record IntakeOutcome(string Message, string LatencyText)
{
    /// <summary>The outcome for <paramref name="draft"/> (null: the parser gave no draft) after <paramref name="elapsed"/>.</summary>
    public static IntakeOutcome For(WorkOrderIntakeDraft? draft, TimeSpan elapsed) =>
        new(MessageFor(draft), $"{elapsed.TotalSeconds:0.0} s");

    private static string MessageFor(WorkOrderIntakeDraft? draft) =>
        draft is null
            ? "The request could not be read. Fill the form by hand."
            : $"Form filled. Review it before saving. Suggested category: {draft.Category}.{ReviewNote(draft.DueDate)}";

    private static string ReviewNote(IntakeDueDate dueDate) =>
        dueDate.NeedsReview ? " Due date needs review: the date read was not valid, so it is left blank." : "";
}
