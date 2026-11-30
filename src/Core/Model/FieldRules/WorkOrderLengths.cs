namespace ClearMeasure.Bootcamp.Core.Model.FieldRules;

/// <summary>
/// Shared work-order field length checks used by the per-field <see cref="WorkOrderTitleRule"/> and
/// sibling rule value objects.
/// </summary>
internal static class WorkOrderLengths
{
    /// <summary>True when <paramref name="value"/> is non-null and longer than <paramref name="maxLength"/>.</summary>
    internal static bool Exceeds(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength;
}
