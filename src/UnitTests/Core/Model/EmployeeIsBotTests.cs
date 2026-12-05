using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.Constants;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Core.Model;

[TestFixture]
public class EmployeeIsBotTests
{
    [Test]
    public void WhenEmployeeHasBotRole_IsBotShouldBeTrue()
    {
        var employee = EmployeeBuilder.Create("bot").WithRole(Roles.Bot, canCreate: false, canFulfill: false).Build();

        employee.IsBot().ShouldBeTrue();
    }

    [Test]
    public void WhenEmployeeLacksBotRole_IsBotShouldBeFalse()
    {
        var employee = EmployeeBuilder.Create("staff").WithRole("Fulfiller", canCreate: false, canFulfill: true).Build();

        employee.IsBot().ShouldBeFalse();
    }
}
