using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.DataAccess.Teeing;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.Handlers;

/// <summary>
/// Verifies the scientist candidate produces the same per-status counts as the SQL GroupBy control
/// against a seeded database, so teeing compares like-for-like.
/// </summary>
[TestFixture]
public class WorkOrderCountByStatusCandidateTests
{
    [Test]
    public async Task ShouldMatchControlHandler_WhenSeededWithSeveralStatuses()
    {
        await GivenOrdersAcrossStatusesAsync();

        var candidateResult = await CandidateCountsAsync();
        var controlResult = await ControlCountsAsync();

        candidateResult.ShouldBe(controlResult);
    }

    private static async Task GivenOrdersAcrossStatusesAsync()
    {
        var creator = EmployeeBuilder.Create(TestData.UserName("wocbscand"))
            .WithFirstName("First").WithLastName("Last").Build();
        await WorkOrderQuerySteps.SaveOrdersAsync(creator,
            WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Assigned).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.InProgress).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Complete).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Cancelled).Build(),
            WorkOrderBuilder.For(creator, WorkOrderStatus.Cancelled).Build());
    }

    private static async Task<Dictionary<string, int>> CandidateCountsAsync()
    {
        var candidate = new WorkOrderCountByStatusCandidate(TestHost.GetRequiredService<DataContext>());
        return await candidate.CountAsync(CancellationToken.None);
    }

    private static async Task<Dictionary<string, int>> ControlCountsAsync()
    {
        var handler = new WorkOrderCountByStatusQueryHandler(TestHost.GetRequiredService<DataContext>());
        return await handler.Handle(new WorkOrderCountByStatusQuery());
    }
}
