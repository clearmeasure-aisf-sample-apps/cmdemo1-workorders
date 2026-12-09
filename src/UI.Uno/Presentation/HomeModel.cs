using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using Uno.Extensions.Reactive;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>MVUX presentation model for the home dashboard.</summary>
public partial record HomeModel(IBus Bus, IUserSession UserSession)
{
    private const int RecentCount = 10;

    /// <summary>Reactive dashboard feed loading summary, status counts, and recent work orders.</summary>
    public IFeed<HomeDashboardSnapshot> Dashboard => Feed.Async(async ct =>
    {
        var userName = await UserSession.GetCurrentUserNameAsync();
        if (string.IsNullOrEmpty(userName))
        {
            return new HomeDashboardSnapshot();
        }

        var user = await UserSession.GetCurrentUserAsync();
        var summary = await Bus.Send(new WorkOrderSearchSummaryQuery(userName));
        var counts = await Bus.Send(new WorkOrderCountByStatusQuery());
        var recent = await Bus.Send(new RecentWorkOrdersQuery(RecentCount));
        return new HomeDashboardSnapshot
        {
            UserName = userName,
            CanCreate = user?.CanCreateWorkOrder() == true,
            Summary = summary,
            StatusCounts = counts,
            Recent = recent
        };
    });
}
