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

    private IQueryable<WorkOrder>? _queryable;
    private Employee? _assignee;
    private ChurchCalendar _calendar = null!;

    // ReSharper disable once UnassignedField.Global -- BenchmarkDotNet assigns [Params] fields by reflection
    [Params(1000, 10000)]
    public int Count;

    /// <summary>
    /// Builds the deterministic work-order list and its in-memory IQueryable for this parameter.
    /// </summary>
    [GlobalSetup]
    public void BuildFixture()
    {
        var orders = WorkOrderData.BuildWorkOrders(Count);
        _queryable = orders.AsQueryable();
        _assignee = orders[0].Assignee;
        _calendar = new ChurchCalendar(FixedClock);
    }

    /// <summary>
    /// Filters the query by status via <see cref="WorkOrderQueryFilters"/>.
    /// </summary>
    [Benchmark]
    public int FilterByStatus()
    {
        var specification = new WorkOrderSpecificationQuery();
        specification.MatchStatus(WorkOrderStatus.InProgress);
        return WorkOrderQueryFilters.Apply(_queryable!, specification, FixedClock, _calendar).Count();
    }

    /// <summary>
    /// Filters the query by assignee and status via <see cref="WorkOrderQueryFilters"/>.
    /// </summary>
    [Benchmark]
    public int FilterByAssigneeAndStatus()
    {
        var specification = new WorkOrderSpecificationQuery();
        specification.MatchStatus(WorkOrderStatus.Draft);
        specification.MatchAssignee(_assignee);
        return WorkOrderQueryFilters.Apply(_queryable!, specification, FixedClock, _calendar).Count();
    }

    /// <summary>
    /// Filters the query to overdue-only via <see cref="WorkOrderQueryFilters.Overdue"/> with a fixed date.
    /// </summary>
    [Benchmark]
    public int FilterOverdueOnly()
    {
        return WorkOrderQueryFilters.Overdue(_queryable!, _calendar.Today).Count();
    }
}
