using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model.StateCommands;

[TestFixture]
public class AddAttachmentMetadataCommandTests
{
    [Test]
    public void AddAttachmentMetadataCommand_ShouldAddAttachment()
    {
        var (command, workOrder, uploader) = CreateCommand("damage-photo.jpg");
        var uploadDate = new DateTime(2025, 3, 1, 8, 0, 0);

        var attachment = command.CreateAttachment(uploadDate);

        attachment.FileName.ShouldBe("damage-photo.jpg");
        attachment.ContentType.ShouldBe("image/jpeg");
        attachment.FileSize.ShouldBe(4096L);
        attachment.WorkOrderId.ShouldBe(workOrder.Id);
        attachment.UploadedById.ShouldBe(uploader.Id);
        attachment.UploadedDate.ShouldBe(uploadDate);
    }

    [Test]
    public void CreateAttachment_WhenFileNameIsBlank_ThrowsWithExactMessage()
    {
        var (command, _, _) = CreateCommand(string.Empty);

        var exception = Should.Throw<ArgumentException>(() => command.CreateAttachment(new DateTime(2025, 3, 1, 8, 0, 0)));

        exception.Message.ShouldBe("FileName is required. (Parameter 'FileName')");
        exception.ParamName.ShouldBe("FileName");
    }

    private static (AddAttachmentMetadataCommand Command, WorkOrder Order, Employee Uploader) CreateCommand(
        string fileName)
    {
        var workOrder = WorkOrderBuilder.Create().Build();
        var uploader = ObjectMother.Employee("jpalermo", "Jeffrey", "Palermo", "jp@example.com");
        var command = new AddAttachmentMetadataCommand(workOrder, uploader, fileName, "image/jpeg", 4096);
        return (command, workOrder, uploader);
    }
}
