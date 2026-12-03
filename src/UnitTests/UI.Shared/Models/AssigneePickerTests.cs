using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;
using WorkOrderManageSteps = ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage.WorkOrderManageSteps;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class AssigneePickerTests
{
    [Test]
    public void VariantA_Should_ListEveryEmployee_WithBlankEntryFirst()
    {
        var options = AssigneePicker.VariantA(
        [WorkOrderManageSteps.NonFulfillingViewer("viewer-1"), WorkOrderManageSteps.DistinctFulfiller("fulfiller-1")]);

        options.Select(option => option.Value).ShouldBe(new[] { "", "viewer-1", "fulfiller-1" });
        options.Select(option => option.Text).ShouldBe(new[] { "", "viewer-1 View", "fulfiller-1 Ful" });
        options.ShouldAllBe(option => !option.Suggested);
    }

    [Test]
    public void VariantB_Should_ExcludeEmployeesWhoCannotFulfil()
    {
        var options = AssigneePicker.VariantB(
        [WorkOrderManageSteps.NonFulfillingViewer("viewer-1"), WorkOrderManageSteps.DistinctFulfiller("fulfiller-1")],
            currentUserName: "fulfiller-1",
            openWorkloadByUser: new Dictionary<string, int>());

        options.Select(option => option.Value).ShouldBe(new[] { "fulfiller-1" });
    }

    [Test]
    public void VariantB_Should_SortByOpenWorkloadAscending()
    {
        var workload = new Dictionary<string, int>
        {
            ["fulfiller-1"] = 5,
            ["fulfiller-2"] = 3,
            ["fulfiller-3"] = 1
        };
        var options = AssigneePicker.VariantB(
            [
                WorkOrderManageSteps.DistinctFulfiller("fulfiller-1"),
                WorkOrderManageSteps.DistinctFulfiller("fulfiller-2"),
                WorkOrderManageSteps.DistinctFulfiller("fulfiller-3")
            ],
            currentUserName: "nobody",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(new[] { "fulfiller-3", "fulfiller-2", "fulfiller-1" });
    }

    [Test]
    public void VariantB_Should_PutCurrentUserFirst_EvenWithHighestWorkload()
    {
        var workload = new Dictionary<string, int>
        {
            ["fulfiller-1"] = 9,
            ["fulfiller-2"] = 0
        };
        var options = AssigneePicker.VariantB(
        [
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-1"),
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-2")
        ],
            currentUserName: "fulfiller-1",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(new[] { "fulfiller-1", "fulfiller-2" });
    }

    [Test]
    public void VariantB_Should_MarkOnlyFirstOptionSuggested()
    {
        var options = AssigneePicker.VariantB(
        [
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-1"),
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-2")
        ],
            currentUserName: "nobody",
            openWorkloadByUser: new Dictionary<string, int>());

        options.Select(option => option.Suggested).ShouldBe(new[] { true, false });
    }

    [Test]
    public void VariantB_Should_TreatUnknownWorkloadAsZero()
    {
        var workload = new Dictionary<string, int> { ["fulfiller-1"] = 4 };

        var options = AssigneePicker.VariantB(
        [
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-1"),
            WorkOrderManageSteps.DistinctFulfiller("fulfiller-2")
        ],
            currentUserName: "nobody",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(new[] { "fulfiller-2", "fulfiller-1" });
    }

    [Test]
    public void VariantB_Should_BreakWorkloadTiesByDisplayName()
    {
        var zebra = EmployeeBuilder.Create("zeta")
            .WithFirstName("Zed").WithLastName("Zebra").WithEmail("zeta@example.test")
            .WithRole("fulfiller", canCreate: false, canFulfill: true).Build();
        var aardvark = EmployeeBuilder.Create("alpha")
            .WithFirstName("Ann").WithLastName("Aardvark").WithEmail("alpha@example.test")
            .WithRole("fulfiller", canCreate: false, canFulfill: true).Build();

        var options = AssigneePicker.VariantB(
            [zebra, aardvark],
            currentUserName: "nobody",
            openWorkloadByUser: new Dictionary<string, int>());

        options.Select(option => option.Value).ShouldBe(new[] { "alpha", "zeta" });
    }
}
