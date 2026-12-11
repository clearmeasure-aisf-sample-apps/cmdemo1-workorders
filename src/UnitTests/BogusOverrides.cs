using AutoBogus;
using Bogus.Extensions;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services.Impl;

namespace ClearMeasure.Bootcamp.UnitTests;

internal class BogusOverrides : AutoGeneratorOverride
{
    public override bool CanOverride(AutoGenerateContext context)
    {
        return true;
    }

    public override void Generate(AutoGenerateOverrideContext context)
    {
        // WorkOrderStatus has no public parameterless ctor, so AutoBogus hands the override a null
        // instance; it must be selected by type rather than by a pattern match on the instance.
        if (context.GenerateType == typeof(WorkOrderStatus))
        {
            context.Instance = PickStatus(context);
            return;
        }

        switch (context.Instance)
        {
            case WorkOrder order:
                PopulateWorkOrder(order, context);
                break;
            case WorkOrderSpecificationQuery query:
                query.StatusKey = PickStatus(context).Key;
                break;
            case Employee employee:
                employee.MiddleName = null;
                employee.PreferredLanguage = context.Faker.PickRandom("en-US", "es-ES", "fr-FR", "de-DE", "pt-BR");
                break;
        }
    }

    private static WorkOrderStatus PickStatus(AutoGenerateOverrideContext context) =>
        context.Faker.PickRandom((IEnumerable<WorkOrderStatus>)WorkOrderStatus.GetAllItems());

    private static void PopulateWorkOrder(WorkOrder order, AutoGenerateOverrideContext context)
    {
        order.Number = new WorkOrderNumberGenerator().GenerateNumber();
        order.Title = order.Title.ClampLength(WorkOrderTitleRule.MinimumTitleLength, WorkOrder.TitleMaxLength); // save minimum, HasMaxLength(600)
        order.Description = order.Description.ClampLength(1, 4000); // HasMaxLength(4000)
        order.RoomNumber = order.RoomNumber.ClampLength(1, WorkOrder.RoomNumberEntryMaxLength);
        order.Building = order.Building.ClampLength(1, WorkOrder.BuildingMaxLength);
        order.Floor = order.Floor.ClampLength(1, WorkOrder.FloorMaxLength);
        order.Priority = context.Faker.PickRandom(WorkOrderPriority.Low, WorkOrderPriority.Medium, WorkOrderPriority.High);
        // SaveDraft refuses a newly set past due date, so generated dates stay null or in the future.
        order.DueDate = context.Faker.Random.Bool()
            ? DateOnly.FromDateTime(context.Faker.Date.Future())
            : null;
    }
}
