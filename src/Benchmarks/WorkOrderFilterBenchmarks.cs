using BenchmarkDotNet.Attributes;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.DataAccess.Handlers;

namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// Benchmarks the in-memory IQueryable filters that the search handlers share
/// (<see cref="WorkOrderQueryFilters"/>), against a deterministic work-order list.
/// </summary>
[MemoryDiagnoser]
public class WorkOrderFilterBenchmarks
{
    private static readonly TimeProvider FixedClock = new FixedTimeProvider(
        new DateTimeOffset(2025, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private IQueryable<WorkOrder>? queryable;
    private Employee? assignee;
    private ChurchCalendar calendar = null!;

    [Params(1000, 10000)]
    public int Count { get; set; }

    /// <summary>
    /// Builds the deterministic work-order list and its in-memory IQueryable for this parameter.
    /// </summary>
    [GlobalSetup]
    public void BuildFixture()
    {
        var orders = WorkOrderData.BuildWorkOrders(Count);
        queryable = orders.AsQueryable();
        assignee = orders[0].Assignee;
        calendar = new ChurchCalendar(FixedClock);
    }

    /// <summary>
    /// Filters the query by status via <see cref="WorkOrderQueryFilters.Apply"/>.
    /// </summary>
    [Benchmark]
    public int FilterByStatus()
    {
        var specification = new WorkOrderSpecificationQuery();
        specification.MatchStatus(WorkOrderStatus.InProgress);
        return WorkOrderQueryFilters.Apply(queryable!, specification, FixedClock, calendar).Count();
    }

    /// <summary>
    /// Filters the query by assignee and status via <see cref="WorkOrderQueryFilters.Apply"/>.
    /// </summary>
    [Benchmark]
    public int FilterByAssigneeAndStatus()
    {
        var specification = new WorkOrderSpecificationQuery();
        specification.MatchStatus(WorkOrderStatus.Draft);
        specification.MatchAssignee(assignee);
        return WorkOrderQueryFilters.Apply(queryable!, specification, FixedClock, calendar).Count();
    }

    /// <summary>
    /// Filters the query to overdue-only via <see cref="WorkOrderQueryFilters.Overdue"/> with a fixed date.
    /// </summary>
    [Benchmark]
    public int FilterOverdueOnly()
    {
        return WorkOrderQueryFilters.Overdue(queryable!, calendar.Today).Count();
    }
}
