using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.Handlers;

[TestFixture]
public class UnassignedCountQueryHandlerTests
{
    [Test]
    public async Task ShouldReturnAccurateDraftCountFromSeededDatabase()
    {
        var before = await CountAsync();
        var creator = EmployeeBuilder.Create(TestData.UserName("uac"))
            .WithFirstName("First").WithLastName("Last").Build();
        await using (var context = TestHost.GetRequiredService<DataContext>())
        {
            context.Add(creator);
            context.AddRange(
                WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).Build(),
                WorkOrderBuilder.For(creator, WorkOrderStatus.Draft).Build(),
                WorkOrderBuilder.For(creator, WorkOrderStatus.Assigned).Build(),
                WorkOrderBuilder.For(creator, WorkOrderStatus.InProgress).Build(),
                WorkOrderBuilder.For(creator, WorkOrderStatus.Complete).Build(),
                WorkOrderBuilder.For(creator, WorkOrderStatus.Cancelled).Build());
            await context.SaveChangesAsync();
        }

        var after = await CountAsync();

        (after - before).ShouldBe(2);
    }

    private static async Task<int> CountAsync()
    {
        var handler = new UnassignedCountQueryHandler(TestHost.GetRequiredService<DataContext>());
        return (await handler.Handle(new UnassignedCountQuery())).Count;
    }
}