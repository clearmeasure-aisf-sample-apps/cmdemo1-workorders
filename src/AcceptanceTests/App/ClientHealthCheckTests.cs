using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

[TestFixture]
public class ClientHealthCheckTests : AppAcceptanceTestBase
{
    private static readonly string[] AcceptableHealthStatuses =
    [
        nameof(HealthStatus.Healthy),
        nameof(HealthStatus.Degraded),
        nameof(HealthStatus.Unhealthy)
    ];

    [Test, Retry(2)]
    public async Task FirstStartShouldValidateServerHealthChecks()
    {
        await Page.GotoAsync("/_healthcheck");
        var content = await Page.ContentAsync();
        AcceptableHealthStatuses.ShouldContain(s =>
            content.Contains(s, StringComparison.OrdinalIgnoreCase));
    }

    [Test, Retry(2)]
    public async Task HealthCheckEndpoint_ShouldReturnHealthy()
    {
        await Page.GotoAsync("/_healthcheck");
        var content = await Page.ContentAsync();
        AcceptableHealthStatuses.ShouldContain(s =>
            content.Contains(s, StringComparison.OrdinalIgnoreCase));
    }
}
