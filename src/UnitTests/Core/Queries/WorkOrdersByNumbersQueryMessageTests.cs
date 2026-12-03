using ClearMeasure.Bootcamp.Core.Queries;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Queries;

/// <summary>
/// Pins the user-visible <see cref="WorkOrdersByNumbersQuery.MaxNumbersMessage"/> wording.
/// </summary>
[TestFixture]
public class WorkOrdersByNumbersQueryMessageTests
{
    [Test]
    public void MaxNumbersMessage_MatchesShippedWording()
    {
        WorkOrdersByNumbersQuery.MaxNumbersMessage.ShouldBe("At most 100 numbers.");
    }

    [Test]
    public void MaxNumbersMessage_EmbedsMaxNumbers()
    {
        WorkOrdersByNumbersQuery.MaxNumbersMessage.ShouldBe(
            $"At most {WorkOrdersByNumbersQuery.MaxNumbers} numbers.");
    }
}
