using System.Net;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class Wave1FeatureFlagIntegrationTests
{
    [TestCaseSource(nameof(GatedRequests))]
    public async Task SingleApi_Should_Return403Problem_When_FlagIsOff(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: false);

        using var response = await factory.PostSingleApiAsync(request);

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, flagKey);
    }

    [TestCaseSource(nameof(GatedRequests))]
    public async Task Send_Should_ThrowFeatureDisabled_When_FlagIsOff(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: false);

        var ex = await Should.ThrowAsync<FeatureDisabledException>(() => factory.SendAsync(request));

        ex.FeatureName.ShouldBe(flagKey);
    }

    [TestCaseSource(nameof(GatedRequests))]
    public async Task SingleApi_Should_Return200_When_FlagIsOn(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: true);

        using var response = await factory.PostSingleApiAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static IEnumerable<TestCaseData> GatedRequests()
    {
        yield return new TestCaseData(FeatureFlagNames.StatusHistory, new WorkOrderStatusHistoryQuery(Guid.NewGuid()))
            .SetName("StatusHistory_Gated");
        yield return new TestCaseData(FeatureFlagNames.SlaHealthCard, new SlaHealthQuery())
            .SetName("SlaHealthCard_Gated");
        yield return new TestCaseData(FeatureFlagNames.Reports, new WorkOrderReportsQuery())
            .SetName("Reports_Gated");
        yield return new TestCaseData(FeatureFlagNames.NotificationsPanel, new NotificationsPanelQuery("tlovejoy"))
            .SetName("NotificationsPanel_Gated");
    }
}
