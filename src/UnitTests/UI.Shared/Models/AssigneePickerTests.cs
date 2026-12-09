using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class AssigneePickerTests
{
    [Test]
    public void VariantA_Should_ListEveryEmployee_WithBlankEntryFirst()
    {
        var viewer = EmployeeBuilder.Create("viewer-1").WithFirstName("viewer-1").WithLastName("View")
            .WithEmail("viewer-1@example.test").WithRole("viewer", canCreate: false, canFulfill: false).Build();
        var fulfiller = EmployeeBuilder.Create("fulfiller-1").WithFirstName("fulfiller-1").WithLastName("Ful")
            .WithEmail("fulfiller-1@example.test").WithRole("fulfiller", canCreate: false, canFulfill: true).Build();

        var options = AssigneePicker.VariantA([viewer, fulfiller]);

        options.Select(option => option.Value).ShouldBe(["", "viewer-1", "fulfiller-1"]);
        options.Select(option => option.Text).ShouldBe(["", "viewer-1 View", "fulfiller-1 Ful"]);
        options.ShouldAllBe(option => !option.Suggested);
    }

    [Test]
    public void VariantB_Should_ExcludeEmployeesWhoCannotFulfil()
    {
        var viewer = EmployeeBuilder.Create("viewer-1").WithFirstName("viewer-1").WithLastName("View")
            .WithEmail("viewer-1@example.test").WithRole("viewer", canCreate: false, canFulfill: false).Build();

        var options = AssigneePicker.VariantB(
            [viewer, ObjectMother.Fulfiller("fulfiller-1")],
            currentUserName: "fulfiller-1",
            openWorkloadByUser: new Dictionary<string, int>());

        options.Select(option => option.Value).ShouldBe(["fulfiller-1"]);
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
                ObjectMother.Fulfiller("fulfiller-1"),
                ObjectMother.Fulfiller("fulfiller-2"),
                ObjectMother.Fulfiller("fulfiller-3")
            ],
            currentUserName: "nobody",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(["fulfiller-3", "fulfiller-2", "fulfiller-1"]);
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
            [ObjectMother.Fulfiller("fulfiller-1"), ObjectMother.Fulfiller("fulfiller-2")],
            currentUserName: "fulfiller-1",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(["fulfiller-1", "fulfiller-2"]);
    }

    [Test]
    public void VariantB_Should_MarkOnlyFirstOptionSuggested()
    {
        var options = AssigneePicker.VariantB(
            [ObjectMother.Fulfiller("fulfiller-1"), ObjectMother.Fulfiller("fulfiller-2")],
            currentUserName: "nobody",
            openWorkloadByUser: new Dictionary<string, int>());

        options.Select(option => option.Suggested).ShouldBe([true, false]);
    }

    [Test]
    public void VariantB_Should_TreatUnknownWorkloadAsZero()
    {
        var workload = new Dictionary<string, int> { ["fulfiller-1"] = 4 };

        var options = AssigneePicker.VariantB(
            [ObjectMother.Fulfiller("fulfiller-1"), ObjectMother.Fulfiller("fulfiller-2")],
            currentUserName: "nobody",
            openWorkloadByUser: workload);

        options.Select(option => option.Value).ShouldBe(["fulfiller-2", "fulfiller-1"]);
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

        options.Select(option => option.Value).ShouldBe(["alpha", "zeta"]);
    }
}
