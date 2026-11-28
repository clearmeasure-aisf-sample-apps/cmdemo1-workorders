namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Internal test factory for <see cref="WorkOrderStatus"/> instances so unit tests
/// can create separate instances without reflection.
/// </summary>
internal static class WorkOrderStatusTestFactory
{
    /// <summary>Creates a distinct <see cref="WorkOrderStatus"/> instance with the given field values.</summary>
    public static WorkOrderStatus Create(string code, string key, string friendlyName, byte sortBy) =>
        new(code, key, friendlyName, sortBy);
}
