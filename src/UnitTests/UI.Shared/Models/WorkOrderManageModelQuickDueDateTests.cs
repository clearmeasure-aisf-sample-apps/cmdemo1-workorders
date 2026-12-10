using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class WorkOrderManageModelQuickDueDateTests
{
    [Test]
    public void QuickDueDate_Today_SetsChicagoToday()
    {
        var model = ModelFrozenAt(ChurchClock.NoonUtcOn(2026, 3, 10));

        model.SetDueDateQuick(QuickDueDate.Today);

        model.DueDateInput.ShouldBe(new DateOnly(2026, 3, 10));
    }

    [Test]
    public void QuickDueDate_Tomorrow_SetsChicagoTomorrow()
    {
        var model = ModelFrozenAt(ChurchClock.NoonUtcOn(2026, 3, 10));

        model.SetDueDateQuick(QuickDueDate.Tomorrow);

        model.DueDateInput.ShouldBe(new DateOnly(2026, 3, 11));
    }

    [Test]
    public void QuickDueDate_NextWeek_SetsPlusSevenDays()
    {
        var model = ModelFrozenAt(ChurchClock.NoonUtcOn(2026, 3, 10));

        model.SetDueDateQuick(QuickDueDate.NextWeek);

        model.DueDateInput.ShouldBe(new DateOnly(2026, 3, 17));
    }

    [Test]
    public void QuickDueDate_Clear_SetsNull()
    {
        var model = ModelFrozenAt(ChurchClock.NoonUtcOn(2026, 3, 10));
        model.SetDueDateQuick(QuickDueDate.Today);

        model.SetDueDateQuick(QuickDueDate.Clear);

        model.DueDateInput.ShouldBeNull();
    }

    [Test]
    public void QuickDueDate_UsesTheChicagoDay_WhenUtcIsAlreadyTheNextDay()
    {
        // 03:00 UTC on 1 June 2026 is still the evening of 31 May in America/Chicago,
        // so the church calendar day is one behind the UTC date.
        var model = ModelFrozenAt(ChurchClock.AtUtc(new DateTimeOffset(2026, 6, 1, 3, 0, 0, TimeSpan.Zero)));

        model.SetDueDateQuick(QuickDueDate.Today);

        model.DueDateInput.ShouldBe(new DateOnly(2026, 5, 31));
    }

    [Test]
    public void QuickDueDate_RejectsAnUnknownPreset()
    {
        var model = ModelFrozenAt(ChurchClock.NoonUtcOn(2026, 3, 10));

        var act = () => model.SetDueDateQuick((QuickDueDate)99);

        act.ShouldThrow<ArgumentOutOfRangeException>();
    }

    private static WorkOrderManageModel ModelFrozenAt(TimeProvider clock)
    {
        var creator = EmployeeBuilder.Create("quickdate").Build();
        var workOrder = WorkOrderBuilder.Create()
            .WithId(Guid.NewGuid())
            .WithNumber("WO-QUICK")
            .WithTitle("Quick due date")
            .WithDescription("Desc")
            .WithStatus(WorkOrderStatus.Draft)
            .CreatedBy(creator)
            .Build();
        return WorkOrderManageModel.For(EditMode.Edit, workOrder, clock, new ChurchCalendar(clock));
    }
}