using ClearMeasure.Bootcamp.Core.Import;
using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Import;

[TestFixture]
public class WorkOrderBulkImportRowTests
{
    [Test]
    public void ShouldReturnValidRecord_WhenAllColumnsPresent()
    {
        var header = CsvHeader.Parse("Title,Description,CreatorUsername,RoomNumber,Building,Priority,DueDate");
        var fields = new List<string> { "Fix leak", "Under sink", "u1", "101", "North Hall", "High", "2026-11-05" };

        var row = WorkOrderBulkImportRow.Create(header, fields, 2);

        row.LineNumber.ShouldBe(2);
        row.Title.ShouldBe("Fix leak");
        row.Description.ShouldBe("Under sink");
        row.CreatorUsername.ShouldBe("u1");
        row.RoomNumber.ShouldBe("101");
        row.Building.ShouldBe("North Hall");
        row.Priority.ShouldBe(WorkOrderPriority.High);
        row.DueDate.ShouldBe(new DateOnly(2026, 11, 5));
        row.Error.ShouldBeNull();
    }

    [Test]
    public void ShouldReturnParserError_WhenPriorityInvalid()
    {
        var header = CsvHeader.Parse("Title,Description,CreatorUsername,RoomNumber,Building,Priority,DueDate");
        var fields = new List<string> { "Fix leak", "Under sink", "u1", "101", "North Hall", "Urgent", "2026-11-05" };

        var row = WorkOrderBulkImportRow.Create(header, fields, 3);

        row.LineNumber.ShouldBe(3);
        row.Title.ShouldBe("Fix leak");
        row.Description.ShouldBe("Under sink");
        row.CreatorUsername.ShouldBe("u1");
        row.RoomNumber.ShouldBe("101");
        row.Building.ShouldBe("North Hall");
        row.Priority.ShouldBeNull();
        row.DueDate.ShouldBe(new DateOnly(2026, 11, 5));
        row.Error.ShouldBe("Priority 'Urgent' is not valid. Expected one of: Low, Medium, High.");
    }
}
