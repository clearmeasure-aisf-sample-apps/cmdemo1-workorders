using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using MediatR;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class WorkOrderToolsSaveDescriptionLengthTests
{
    [Test]
    public async Task SaveWorkOrder_DescriptionOver4000_ReturnsLengthMessageWithoutSaving()
    {
        var bus = new StubWorkOrderToolsBus();

        var result = await WorkOrderTools.SaveWorkOrder(bus, "WO-001", "creator1",
            description: new string('D', WorkOrder.DescriptionMaxLength + 1));

        result.ShouldBe(WorkOrderDescriptionRule.Message);
        bus.SavedCommands.ShouldBeEmpty();
    }

    [Test]
    public async Task SaveWorkOrder_DescriptionAt4000_SendsSaveDraft()
    {
        var bus = new StubWorkOrderToolsBus();

        await WorkOrderTools.SaveWorkOrder(bus, "WO-001", "creator1",
            description: new string('D', WorkOrder.DescriptionMaxLength));

        bus.SavedCommands.Count.ShouldBe(1);
        bus.SavedCommands[0].WorkOrder.Description!.Length.ShouldBe(WorkOrder.DescriptionMaxLength);
    }

    private class StubWorkOrderToolsBus : IBus
    {
        private readonly Employee _creator = EmployeeBuilder.Create("creator1")
            .WithFirstName("Creator")
            .WithLastName("One")
            .WithEmail("creator1@example.com")
            .Build();

        private readonly WorkOrder _workOrder;

        public StubWorkOrderToolsBus()
        {
            _workOrder = new WorkOrder
            {
                Number = "WO-001",
                Title = "Original title",
                Description = "Original description",
                Status = WorkOrderStatus.Draft,
                Creator = _creator
            };
        }

        public List<SaveDraftCommand> SavedCommands { get; } = [];

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            object response = request switch
            {
                WorkOrderByNumberQuery => _workOrder,
                EmployeeByUserNameQuery => _creator,
                SaveDraftCommand command => Record(command),
                _ => throw new NotSupportedException(request.GetType().Name)
            };
            return Task.FromResult((TResponse)response);
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => Task.CompletedTask;

        private StateCommandResult Record(SaveDraftCommand command)
        {
            SavedCommands.Add(command);
            return new StateCommandResult(command.WorkOrder);
        }
    }
}
