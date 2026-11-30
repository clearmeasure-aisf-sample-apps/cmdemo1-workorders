using ClearMeasure.Bootcamp.UI.Shared.Models;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Models;

[TestFixture]
public class ResultCountTextTests
{
    [TestCase(30, "30 of 30")]
    [TestCase(0, "0 of 0")]
    public void CountText_All_ReturnsTotalOfTotal(int total, string expected)
    {
        ResultCountText.All(total).CountText.ShouldBe(expected);
    }

    [TestCase(25, 60, "25 of 60")]
    [TestCase(0, 0, "0 of 0")]
    [TestCase(1, 1, "1 of 1")]
    public void CountText_ReturnsCountOfTotal(int count, int total, string expected)
    {
        new ResultCountText(count, total).CountText.ShouldBe(expected);
    }

    [Test]
    public void RangeText_Empty_ReturnsZeroOfZeroWithoutDashRange()
    {
        new ResultCountText(0, 0).RangeText(0, 0).ShouldBe("Showing 0 of 0 work orders");
    }

    [Test]
    public void RangeText_Single_ReturnsSingularWorkOrder()
    {
        new ResultCountText(1, 1).RangeText(1, 1).ShouldBe("Showing 1–1 of 1 work order");
    }

    [Test]
    public void RangeText_PartialPage_ReturnsPluralWorkOrders()
    {
        new ResultCountText(25, 60).RangeText(1, 25).ShouldBe("Showing 1–25 of 60 work orders");
    }
}
