using System.Linq;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Smoke;

[TestFixture]
public class SmokeChecksFileTests
{
    private static readonly List<SmokeCheck> Checks = SmokeChecksFile.Load();

    [Test]
    public void ShouldHaveAtLeastFiveChecks()
    {
        Checks.Count.ShouldBeGreaterThanOrEqualTo(5);
    }

    [Test]
    public void ShouldHaveUniqueNames()
    {
        Checks.Select(c => c.Name).Distinct().Count().ShouldBe(Checks.Count);
    }

    [TestCaseSource(nameof(CheckNames))]
    public void ShouldStartEveryPathWithSlash(string name)
    {
        Checks.First(c => c.Name == name).Path.ShouldStartWith("/");
    }

    [TestCaseSource(nameof(CheckNames))]
    public void ShouldHaveExactlyOneExpectation(string name)
    {
        var check = Checks.First(c => c.Name == name);
        new[] { check.ExpectFirstLine, check.ExpectBodyContains, check.ExpectJsonProperty }
            .Where(v => v is not null)
            .Count()
            .ShouldBe(1);
    }

    [Test]
    public void ShouldRequireExactHealthyFirstLine()
    {
        Checks.First(c => c.Path == "/_healthcheck").ExpectFirstLine.ShouldBe("Healthy");
    }

    [Test]
    public void ShouldNotUseContainsInDeployHealthCheck()
    {
        var script = File.ReadAllText(Path.Combine(SmokeChecksFile.RepoRoot, "src", "UI", "Server", "CallHealthCheckEndpoint.ps1"));
        script.ShouldNotContain(".Contains(\"Healthy\")");
        script.ShouldContain("-ceq 'Healthy'");
    }

    private static string[] CheckNames => Checks.Select(c => c.Name).ToArray();
}
