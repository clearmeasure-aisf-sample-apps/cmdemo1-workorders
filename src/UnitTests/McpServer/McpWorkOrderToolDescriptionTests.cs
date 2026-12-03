using ClearMeasure.Bootcamp.Core.Model;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class WorkOrderToolDescriptionBuilderTests
{
    [Test]
    public void CreateWorkOrderToolDescription_ExactLiteral()
    {
        WorkOrderFieldRules.CreateWorkOrderToolDescription.ShouldBe(
            "Creates a new draft work order. Requires a title, description, and the username of the creator. Optionally accepts a room number, due date (yyyy-MM-dd), and instructions. Priority values: Low, Medium (default), High (case-insensitive). Building is a short name (max 100 characters).");
    }

    [Test]
    public void BuildingParameterDescription_ExactLiteral()
    {
        WorkOrderFieldRules.BuildingParameterDescription.ShouldBe("Optional building name; max 100 characters");
    }

    [Test]
    public void BuildingParameterClearDescription_ExactLiteral()
    {
        WorkOrderFieldRules.BuildingParameterClearDescription.ShouldBe(
            "Optional building name; max 100 characters; empty clears");
    }

    [Test]
    public void UpdateWorkOrderToolDescription_ExactLiteral()
    {
        WorkOrderFieldRules.UpdateWorkOrderToolDescription.ShouldBe(
            "Updates priority, building, room, and/or due date on an existing draft work order. Requires the work order number and executing username (the creator). Omitted fields are unchanged; empty building/room/due date clears those fields; empty priority is an error. Priority values: Low, Medium, High (case-insensitive). Building: max 100 characters.");
    }

    [Test]
    public void ExecuteWorkOrderCommandToolDescription_ExactLiteral()
    {
        WorkOrderFieldRules.ExecuteWorkOrderCommandToolDescription.ShouldBe(
            "Executes a state command on a work order. Available commands: DraftToAssignedCommand (requires assigneeUsername), AssignedToInProgressCommand, InProgressToAssignedCommand, Shelve, InProgressToCompleteCommand, AssignedToCancelledCommand. Shelve and InProgressToAssignedCommand require a reason of at most 200 characters.");
    }

    [Test]
    public void ShelveReasonParameterDescription_ExactLiteral()
    {
        WorkOrderFieldRules.ShelveReasonParameterDescription.ShouldBe(
            "Reason for shelving (required for Shelve and InProgressToAssignedCommand, at most 200 characters)");
    }
}
