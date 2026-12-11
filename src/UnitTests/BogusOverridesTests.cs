using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests;

[TestFixture]
public class BogusOverridesTests
{
    [Test]
    public void ShouldClampGeneratedRoomNumberToTheFormEntryLimit()
    {
        for (var i = 0; i < 30; i++)
        {
            var order = ObjectMother.Faker<WorkOrder>();
            order.RoomNumber.ShouldNotBeNullOrEmpty();
            order.RoomNumber!.Length.ShouldBeLessThanOrEqualTo(WorkOrder.RoomNumberEntryMaxLength);
        }
    }

    [Test]
    public void ShouldPadGeneratedTitleToTheSaveMinimum()
    {
        var titles = Enumerable.Range(0, 500).Select(_ => ObjectMother.Faker<WorkOrder>().Title);

        titles.ShouldAllBe(title => title!.Length >= WorkOrderTitleRule.MinimumTitleLength);
    }
}
