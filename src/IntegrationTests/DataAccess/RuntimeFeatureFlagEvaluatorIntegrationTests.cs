using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.DataAccess.FeatureFlags;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using OpenFeature.Providers.Memory;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess;

[TestFixture]
public class RuntimeFeatureFlagEvaluatorIntegrationTests
{
    [Test]
    public async Task IsEnabledAsync_Should_EvaluateOpenFeatureProviderAndFallBack_When_ClientIdentifierSet()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [RuntimeFeatureFlagEvaluator.ClientIdentifierKey] = "integration-client",
                [$"FeatureFlags:{FeatureFlagNames.BuildingManagement}"] = "true"
            })
            .Build();
        var provider = new InMemoryProvider(new Dictionary<string, Flag>
        {
            [FeatureFlagNames.VendorManagement] = new Flag<bool>(
                new Dictionary<string, bool> { ["on"] = true, ["off"] = false },
                "on")
        });
        var evaluator = new RuntimeFeatureFlagEvaluator(config, NullLoggerFactory.Instance, _ => provider);

        (await evaluator.IsEnabledAsync(FeatureFlagNames.VendorManagement)).ShouldBeTrue();
        (await evaluator.IsEnabledAsync(FeatureFlagNames.BuildingManagement)).ShouldBeTrue();
        (await evaluator.IsEnabledAsync("unknown-flag")).ShouldBeFalse();
    }
}
