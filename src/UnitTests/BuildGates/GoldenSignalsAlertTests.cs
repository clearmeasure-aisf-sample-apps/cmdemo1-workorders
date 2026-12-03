using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.BuildGates;

/// <summary>
/// The golden signals are four KQL files and one Bicep template that creates four scheduled query
/// rules, disabled by default. This fixture checks the wiring without calling Azure.
/// </summary>
[TestFixture]
public class GoldenSignalsAlertTests
{
    private const string BicepPath = "scripts/appinsights/golden-signals-alerts.bicep";

    [TestCase("golden-error-rate.kql")]
    [TestCase("golden-latency-p95.kql")]
    [TestCase("golden-traffic-drop.kql")]
    [TestCase("golden-saturation.kql")]
    public void KqlFile_Exists_IsLoadedByBicep_ExcludesHealthcheck(string kqlFile)
    {
        var checkout = RepositoryCheckout.Current;
        var kqlPath = checkout.PathOf($"scripts/appinsights/{kqlFile}");

        File.Exists(kqlPath).ShouldBeTrue($"Missing KQL file: {kqlFile}");

        var bicep = File.ReadAllText(checkout.PathOf(BicepPath));
        bicep.Contains($"loadTextContent('{kqlFile}')").ShouldBeTrue($"The Bicep template must load {kqlFile}.");
        File.ReadAllText(kqlPath).Contains("/_healthcheck").ShouldBeTrue($"{kqlFile} must exclude /_healthcheck.");
    }

    [Test]
    public void Bicep_DefaultsEnabledToFalse()
    {
        var bicep = File.ReadAllText(RepositoryCheckout.Current.PathOf(BicepPath));

        bicep.Contains("param enabled bool = false").ShouldBeTrue("The Bicep template must default enabled to false.");
    }

    [Test]
    public void Bicep_DefinesFourScheduledQueryRules()
    {
        var bicep = File.ReadAllText(RepositoryCheckout.Current.PathOf(BicepPath));

        bicep.Split("Microsoft.Insights/scheduledQueryRules@2023-03-15-preview", StringSplitOptions.None).Length.ShouldBe(5);
    }
}
