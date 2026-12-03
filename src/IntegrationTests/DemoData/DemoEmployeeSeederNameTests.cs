using ClearMeasure.Bootcamp.DemoData;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DemoData;

/// <summary>
/// The Octopus deployment step "Seed demo employees" runs the seeder with
/// <c>dotnet test --filter "FullyQualifiedName=ClearMeasure.Bootcamp.DemoData.DemoEmployeeSeeder.SeedDemoEmployees"</c>.
/// A name that drifts makes that filter match nothing, and the step reports success without seeding anyone.
/// </summary>
[TestFixture]
public class DemoEmployeeSeederNameTests
{
    private const string NameTheDeploymentStepSelects = "ClearMeasure.Bootcamp.DemoData.DemoEmployeeSeeder.SeedDemoEmployees";

    [Test]
    public void SeedDemoEmployees_Should_HaveTheFullyQualifiedNameTheDeploymentStepSelects()
    {
        var method = typeof(DemoEmployeeSeeder).GetMethod(nameof(DemoEmployeeSeeder.SeedDemoEmployees));

        $"{method!.DeclaringType!.FullName}.{method.Name}".ShouldBe(NameTheDeploymentStepSelects);
    }

    [Test]
    public void SeedDemoEmployees_Should_BeAnExplicitNUnitTest_SoTheStepRunsOnlyThatOne()
    {
        var method = typeof(DemoEmployeeSeeder).GetMethod(nameof(DemoEmployeeSeeder.SeedDemoEmployees));

        method!.GetCustomAttributes(typeof(TestAttribute), inherit: false).ShouldHaveSingleItem();
        method.GetCustomAttributes(typeof(ExplicitAttribute), inherit: false).ShouldHaveSingleItem();
    }
}
