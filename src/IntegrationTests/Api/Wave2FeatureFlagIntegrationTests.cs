using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class Wave2FeatureFlagIntegrationTests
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

    [TestCaseSource(nameof(ReadableGatedRequests))]
    public async Task SingleApi_Should_Return200_When_FlagIsOn(string flagKey, IRemotableRequest request)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: true);

        using var response = await factory.PostSingleApiAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [TestCase("/api/work-orders/bulk-import")]
    [TestCase("/api/v1.0/work-orders/bulk-import")]
    public async Task BulkImportEndpoint_Should_Return403Problem_When_FlagIsOff(string path)
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.BulkImport, enabled: false);
        using var client = factory.CreateClient();
        using var form = CreateEmptyCsvForm();

        using var response = await client.PostAsync(path, form);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("feature").GetString().ShouldBe(FeatureFlagNames.BulkImport);
    }

    [TestCase("/api/work-orders/bulk-import")]
    [TestCase("/api/v1.0/work-orders/bulk-import")]
    public async Task BulkImportEndpoint_Should_ReachController_When_FlagIsOn(string path)
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.BulkImport, enabled: true);
        using var client = factory.CreateClient();
        using var form = CreateEmptyCsvForm();

        using var response = await client.PostAsync(path, form);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task McpTools_ListTeams_Should_ReturnFeatureDisabledError_When_TeamManagementIsOff()
    {
        await using var teamFactory = new FeatureFlagTestFactory(FeatureFlagNames.TeamManagement, enabled: false);
        using var teamScope = teamFactory.Services.CreateScope();
        var teamBus = teamScope.ServiceProvider.GetRequiredService<IBus>();
        var listTeamsFilter = FeatureDisabledToolFilter.Create(async (_, _) =>
            new CallToolResult { Content = [new TextContentBlock { Text = await TeamTools.ListTeams(teamBus) }] });

        var teamResult = await listTeamsFilter(null!, CancellationToken.None);

        teamResult.IsError.ShouldBe(true);
        teamResult.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text
            .ShouldContain(FeatureFlagNames.TeamManagement);
    }

    [Test]
    public async Task McpTools_CreateDatedWorkOrders_Should_ReturnFeatureDisabledError_When_FlagIsOff()
    {
        await using var datedFactory = new FeatureFlagTestFactory(FeatureFlagNames.DatedWorkOrders, enabled: false);
        using var datedScope = datedFactory.Services.CreateScope();
        var datedBus = datedScope.ServiceProvider.GetRequiredService<IBus>();
        var datedFilter = FeatureDisabledToolFilter.Create(async (_, _) =>
            new CallToolResult
            {
                Content =
                [
                    new TextContentBlock
                    {
                        Text = await WorkOrderTools.CreateDatedWorkOrders(
                            datedBus, TimeProvider.System, "u1", "u2", "Title", "Description", "2026-12-05")
                    }
                ]
            });

        var datedResult = await datedFilter(null!, CancellationToken.None);

        datedResult.IsError.ShouldBe(true);
        datedResult.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text
            .ShouldContain(FeatureFlagNames.DatedWorkOrders);
    }

    [Test]
    public async Task EmployeeWorkLoadQuery_Should_Return200_When_TeamManagementIsOn()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.TeamManagement, enabled: true);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DataContext>();
            await db.Database.EnsureCreatedAsync();
            db.Add(EmployeeBuilder.Create("tlovejoy").WithFirstName("Tim").WithLastName("Lovejoy").Build());
            await db.SaveChangesAsync();
        }

        using var response = await factory.PostSingleApiAsync(new EmployeeWorkLoadQuery("tlovejoy"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static MultipartFormDataContent CreateEmptyCsvForm()
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent("Title,Description,CreatorUsername\n"u8.ToArray());
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/csv");
        form.Add(fileContent, "file", "empty.csv");
        return form;
    }

    private static IEnumerable<TestCaseData> GatedRequests() =>
        ReadableGatedRequests().Concat(WriteGatedRequests());

    private static IEnumerable<TestCaseData> ReadableGatedRequests()
    {
        yield return new TestCaseData(FeatureFlagNames.TeamManagement, new TeamsQuery())
            .SetName("TeamManagement_TeamsQuery");
        yield return new TestCaseData(FeatureFlagNames.TeamManagement, new EmployeeWorkLoadSummaryQuery())
            .SetName("TeamManagement_WorkloadSummary");
        yield return new TestCaseData(FeatureFlagNames.SavedSearchViews, new SavedSearchViewsQuery("tlovejoy"))
            .SetName("SavedSearchViews_Query");
        yield return new TestCaseData(FeatureFlagNames.BulkActions, new WorkOrdersByNumbersQuery(["WO-1"]))
            .SetName("BulkActions_WorkOrdersByNumbers");
        yield return new TestCaseData(FeatureFlagNames.WorkOrderAttachments, new WorkOrderAttachmentsQuery(Guid.NewGuid()))
            .SetName("WorkOrderAttachments_Query");
    }

    private static IEnumerable<TestCaseData> WriteGatedRequests()
    {
        var dummyOrder = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithStatus(WorkOrderStatus.InProgress).Build();
        var dummyUser = EmployeeBuilder.Create("u1").WithFirstName("U").WithLastName("One").WithEmail("u1@example.com").Build();
        yield return new TestCaseData(FeatureFlagNames.TeamManagement, new EmployeeWorkLoadQuery("tlovejoy"))
            .SetName("TeamManagement_EmployeeWorkload");
        yield return new TestCaseData(FeatureFlagNames.TeamManagement, new CreateTeamCommand("Ops", null, []))
            .SetName("TeamManagement_CreateTeam");
        yield return new TestCaseData(FeatureFlagNames.WaitingOnVendor, new InProgressToWaitingOnVendorCommand(dummyOrder, dummyUser))
            .SetName("WaitingOnVendor_Pause");
        yield return new TestCaseData(FeatureFlagNames.WaitingOnVendor, new WaitingOnVendorToInProgressCommand(dummyOrder, dummyUser))
            .SetName("WaitingOnVendor_Resume");
        yield return new TestCaseData(FeatureFlagNames.WaitingOnVendor, new WaitingOnVendorToCancelledCommand(dummyOrder, dummyUser))
            .SetName("WaitingOnVendor_Cancel");
        yield return new TestCaseData(FeatureFlagNames.SavedSearchViews, new SaveSearchViewCommand("u1", "Mine", "OpenOnly=true"))
            .SetName("SavedSearchViews_Save");
        yield return new TestCaseData(FeatureFlagNames.SavedSearchViews, new DeleteSearchViewCommand("u1", Guid.NewGuid()))
            .SetName("SavedSearchViews_Delete");
        yield return new TestCaseData(FeatureFlagNames.WorkOrderAttachments, new RemoveAttachmentCommand(Guid.NewGuid(), Guid.NewGuid(), "u1"))
            .SetName("WorkOrderAttachments_Remove");
        yield return new TestCaseData(FeatureFlagNames.DatedWorkOrders, new CreateDatedWorkOrdersCommand("u1", "u2", "T", "D", [new DateOnly(2026, 12, 5)]))
            .SetName("DatedWorkOrders_Create");
    }
}
