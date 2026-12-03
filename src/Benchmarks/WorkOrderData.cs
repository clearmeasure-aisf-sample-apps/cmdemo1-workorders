using ClearMeasure.Bootcamp.Core.Model;

namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// Builds a deterministic set of work orders for benchmarking: 20 employees with non-empty Guid ids,
/// statuses cycling through all statuses, numbers WO-{i}, ~80-character titles/descriptions, and a
/// mix of past and future due dates.
/// </summary>
public static class WorkOrderData
{
    private const int EmployeeCount = 20;

    private static readonly DateTime CreatedDate = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Builds 20 employees with non-empty Guid ids, deterministically (seed 42 drives id order).
    /// </summary>
    private static List<Employee> BuildEmployees()
    {
        var employees = new List<Employee>(EmployeeCount);
        for (var i = 0; i < EmployeeCount; i++)
        {
            employees.Add(new Employee($"user{i}", $"First{i}", $"Last{i}", $"user{i}@example.org")
            {
                Id = Guid.NewGuid(),
            });
        }
        return employees;
    }

    /// <summary>
    /// Builds <paramref name="count"/> work orders deterministically. Statuses cycle through
    /// <see cref="WorkOrderStatus.GetAllItems"/>; due dates alternate between the past and the future;
    /// a seeded Random(42) chooses which of the 20 employees is assignee and creator.
    /// </summary>
    public static List<WorkOrder> BuildWorkOrders(int count)
    {
        var random = new Random(42);
        var employees = BuildEmployees();
        var allStatuses = WorkOrderStatus.GetAllItems();

        var orders = new List<WorkOrder>(count);
        for (var i = 0; i < count; i++)
        {
            orders.Add(CreateOrder(i, random, employees, allStatuses));
        }
        return orders;
    }

    private static WorkOrder CreateOrder(int i, Random random, List<Employee> employees, IReadOnlyList<WorkOrderStatus> allStatuses)
    {
        var status = allStatuses[i % allStatuses.Count];
        // Even indices are in the past, odd in the future, computed branch-free:
        // sign = -1 for even i, +1 for odd i.
        var offsetDays = 7 + i;
        var sign = (i & 1) * 2 - 1;
        var dueDate = DateOnly.FromDateTime(CreatedDate.AddDays(offsetDays * sign));

        return new WorkOrder
        {
            Id = Guid.NewGuid(),
            Number = $"WO-{i}",
            Title = MakeTitle(i),
            Description = MakeDescription(i),
            Status = status,
            Assignee = employees[random.Next(EmployeeCount)],
            Creator = employees[random.Next(EmployeeCount)],
            DueDate = dueDate,
            CreatedDate = CreatedDate,
        };
    }

    /// <summary>
    /// A ~80-character title, deterministic per index.
    /// </summary>
    private static string MakeTitle(int i) => Pad80($"Repair task {i} for the sanctuary foyer");

    /// <summary>
    /// A ~80-character description, deterministic per index.
    /// </summary>
    private static string MakeDescription(int i) => Pad80($"Describe task {i} in the foyer area for the church bulletin system");

    private static string Pad80(string text)
    {
        var padded = text.PadRight(80, ' ');
        return padded.Substring(0, Math.Min(80, padded.Length));
    }
}
