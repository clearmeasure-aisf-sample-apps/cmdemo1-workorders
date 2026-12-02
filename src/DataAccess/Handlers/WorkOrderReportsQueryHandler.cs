using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

/// <summary>
/// Computes the facility's work order figures for the Reports page.
/// All open counts exclude Complete and Cancelled statuses; completed counts use the same
/// 30-day window and averaging logic as the search page's summary KPI.
/// </summary>
public class WorkOrderReportsQueryHandler(DataContext context, TimeProvider time, ChurchCalendar calendar)
    : IRequestHandler<WorkOrderReportsQuery, WorkOrderReportsData>
{
    private const int CompletedWindowDays = 30;
    private const int WeeksToShow = 8;

    public async Task<WorkOrderReportsData> Handle(WorkOrderReportsQuery request,
        CancellationToken cancellationToken = default)
    {
        var orders = context.Set<WorkOrder>().AsNoTracking();
        var today = calendar.Today;
        var open = WorkOrderQueryFilters.OpenOnly(orders);

        var data = new WorkOrderReportsData
        {
            OverdueCount = await WorkOrderQueryFilters.Overdue(orders, today).CountAsync(cancellationToken)
        };

        await AddCountByStatusAsync(data, open, cancellationToken);
        await AddCountByPriorityAsync(data, open, cancellationToken);
        await AddCountByBuildingAsync(data, open, cancellationToken);
        await AddCompletedPerWeekAsync(data, orders, today, cancellationToken);
        await AddAverageDaysToCloseAsync(data, orders, cancellationToken);

        return data;
    }

    private static async Task AddCountByStatusAsync(WorkOrderReportsData data, IQueryable<WorkOrder> openOrders,
        CancellationToken cancellationToken)
    {
        var statuses = await openOrders
            .Select(wo => wo.Status)
            .ToListAsync(cancellationToken);

        // Group in memory because Status uses a value converter
        var statusGroups = statuses
            .GroupBy(s => s.Key)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var (key, count) in statusGroups)
        {
            data.CountByStatus[key] = count;
        }
    }

    private static async Task AddCountByPriorityAsync(WorkOrderReportsData data, IQueryable<WorkOrder> openOrders,
        CancellationToken cancellationToken)
    {
        var priorities = await openOrders
            .Select(wo => wo.Priority)
            .ToListAsync(cancellationToken);

        // Group in memory because Priority is an enum value converter
        var priorityGroups = priorities
            .GroupBy(p => p.ToString())
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var (key, count) in priorityGroups)
        {
            data.CountByPriority[key] = count;
        }
    }

    private static async Task AddCountByBuildingAsync(WorkOrderReportsData data, IQueryable<WorkOrder> openOrders,
        CancellationToken cancellationToken)
    {
        var buildings = await openOrders
            .Where(wo => wo.Building != null)
            .Select(wo => wo.Building)
            .ToListAsync(cancellationToken);

        var buildingGroups = buildings
            .GroupBy(b => b!)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var (building, count) in buildingGroups)
        {
            data.CountByBuilding[building] = count;
        }
    }

    private static async Task AddCompletedPerWeekAsync(WorkOrderReportsData data, IQueryable<WorkOrder> orders,
        DateOnly today, CancellationToken cancellationToken)
    {
        var weeks = new CompletionWeeks(today, WeeksToShow);
        var startDateTime = weeks.StartDate.ToDateTime(TimeOnly.MinValue);
        var completedDates = await orders
            .Where(wo => wo.Status == WorkOrderStatus.Complete && wo.CompletedDate >= startDateTime)
            .Select(wo => wo.CompletedDate)
            .ToListAsync(cancellationToken);

        data.CompletedPerWeek = weeks.CountCompletions(completedDates.OfType<DateTime>());
    }

    private async Task AddAverageDaysToCloseAsync(WorkOrderReportsData data, IQueryable<WorkOrder> orders,
        CancellationToken cancellationToken)
    {
        var spans = await WorkOrderQueryFilters.CompletionSpansWithin(orders, CompletedWindowDays, time)
            .ToListAsync(cancellationToken);
        var statistics = new CompletionStatistics(spans);

        data.CompletedLast30Days = statistics.Count;
        data.AverageDaysToClose = statistics.AverageDaysToClose;
    }
}
