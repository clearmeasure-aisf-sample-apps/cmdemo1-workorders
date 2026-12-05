namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>One option in the work-order assignee picker.</summary>
/// <param name="Value">The bound value: the employee user name (blank for the unassigned entry).</param>
/// <param name="Text">The displayed text.</param>
/// <param name="Suggested">Whether the small "suggested" marker is shown (first option of variant B).</param>
public sealed record AssigneeOption(string Value, string Text, bool Suggested = false);
