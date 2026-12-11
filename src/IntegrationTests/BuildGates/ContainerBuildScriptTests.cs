using ClearMeasure.Bootcamp.UnitTests.BuildGates;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.BuildGates;

[TestFixture]
public class ContainerBuildScriptTests
{
    [Test]
    public async Task ContainerBuildSelfTest_WhenDecisionsAreExercised_ExitsZero()
    {
        var script = RepositoryCheckout.Current.PathOf("scripts/container-build/ContainerBuild.Tests.ps1");

        var result = await ExternalCommand.Pwsh(script).RunAsync();

        result.ExitCode.ShouldBe(0, result.Output);
        result.Output.ShouldContain("container build self-test passed.");
    }

    [TestCase("ContainerPrivateBuild.ps1", "PrivateBuild.ps1")]
    [TestCase("ContainerAcceptanceTests.ps1", "AcceptanceTests.ps1")]
    public void ContainerScript_WhenRead_RunsTheDriverScriptInABuildContainer(string containerScript, string driverScript)
    {
        var script = RepositoryCheckout.Current.ReadText(containerScript);

        script.ShouldContain("scripts/container-build/ContainerBuild.ps1");
        script.ShouldContain($"Invoke-ContainerBuild -Script \"{driverScript}\" -BoundParameters $PSBoundParameters");
    }

    [TestCase("PrivateBuild.ps1")]
    [TestCase("AcceptanceTests.ps1")]
    public void DriverScript_WhenRead_DoesNotStartAContainer(string driverScript)
    {
        var script = RepositoryCheckout.Current.ReadText(driverScript);

        script.ShouldNotContain("ContainerBuild.ps1");
        script.ShouldNotContain("Invoke-ContainerBuild");
    }

    [Test]
    public void Launcher_WhenRead_PublishesNoPortAndMountsNoCheckout()
    {
        var launcher = RepositoryCheckout.Current.ReadText("scripts/container-build/ContainerBuild.ps1");

        launcher.ShouldNotContain("--publish");
        launcher.ShouldNotContain(" -p ");
        launcher.ShouldNotContain("--mount");
        launcher.ShouldContain("--volume \"$($script:ContainerBuildNuGetVolume):/nuget\"");
        launcher.ShouldContain("NUGET_SCRATCH=/nuget/scratch");
        launcher.ShouldContain("SQL_EXTERNAL=true");
        launcher.ShouldContain("WORKORDERS_BUILD_CONTAINER=1");
    }
}
