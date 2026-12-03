using ClearMeasure.Bootcamp.Core.Model;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// Builds the work-order assignee picker options. Variant A is the legacy list (every employee);
/// variant B lists only employees who can fulfil, ordered by open workload with the current user first.
/// </summary>
public static class AssigneePicker
{
    /// <summary>Legacy picker: every employee in query order, with a blank unassigned entry first.</summary>
    public static IReadOnlyList<AssigneeOption> VariantA(Employee[] employees) =>
        employees
            .Select(employee => new AssigneeOption(employee.UserName, employee.DisplayName))
            .Prepend(new AssigneeOption("", ""))
            .ToList();

    /// <summary>
    /// Workload picker: fulfil-capable employees only, current user first, then open workload
    /// ascending, then display name; the first option carries the suggested marker.
    /// </summary>
    public static IReadOnlyList<AssigneeOption> VariantB(
        Employee[] employees,
        string currentUserName,
        IReadOnlyDictionary<string, int> openWorkloadByUser) =>
        employees
            .Where(employee => employee.CanFulfillWorkOrder())
            .OrderByDescending(employee => employee.UserName == currentUserName)
            .ThenBy(employee => OpenWorkload(employee.UserName, openWorkloadByUser))
            .ThenBy(employee => employee.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select((employee, index) => new AssigneeOption(employee.UserName, employee.DisplayName, index == 0))
            .ToList();

    private static int OpenWorkload(string userName, IReadOnlyDictionary<string, int> openWorkloadByUser) =>
        openWorkloadByUser.TryGetValue(userName, out var open) ? open : 0;
}
