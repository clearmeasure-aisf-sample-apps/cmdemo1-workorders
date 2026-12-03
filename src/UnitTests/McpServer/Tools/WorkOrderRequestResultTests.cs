using ClearMeasure.Bootcamp.McpServer.Tools;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer.Tools;

[TestFixture]
public class WorkOrderRequestResultTests
{
    [Test]
    public async Task ShouldCarryContextAndNoError_WhenLoadSucceeds()
    {
        var creator = WorkOrderToolMother.Creator();
        var draft = WorkOrderToolMother.Draft(creator);
        var bus = new StubToolBus().With(draft);

        var result = await WorkOrderRequestContext.LoadAsync(bus, "WO-1", "jsmith");

        result.Context.ShouldNotBeNull();
        result.Error.ShouldBeNull();
    }

    [Test]
    public async Task ShouldCarryErrorAndNoContext_WhenLoadFails()
    {
        var bus = new StubToolBus();

        var result = await WorkOrderRequestContext.LoadAsync(bus, "WO-404", "jsmith");

        result.Context.ShouldBeNull();
        result.Error.ShouldNotBeNull();
    }
}
