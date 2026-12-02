using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.McpServer.Tools;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UnitTests.TestSupport;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.TeamsAndVendors;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderManage;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages.WorkOrderSearch;
using MediatR;
using Microsoft.AspNetCore.Components.Authorization;
using ModelContextProtocol.Protocol;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public class Wave2FeatureFlagsTests
{
    [TestCase(FeatureFlagNames.TeamManagement)]
    [TestCase(FeatureFlagNames.WaitingOnVendor)]
    [TestCase(FeatureFlagNames.SavedSearchViews)]
    [TestCase(FeatureFlagNames.BulkActions)]
    [TestCase(FeatureFlagNames.WorkOrderAttachments)]
    [TestCase(FeatureFlagNames.CsvExport)]
    [TestCase(FeatureFlagNames.BulkImport)]
    [TestCase(FeatureFlagNames.DatedWorkOrders)]
    [TestCase(FeatureFlagNames.VoiceDictation)]
    [TestCase(FeatureFlagNames.SpeechReadAloud)]
    public void NewWave2Flags_Should_DefaultToEnabled(string key)
    {
        FeatureFlagCatalog.GetDefault(key).ShouldBeTrue();
    }

    [TestCase(false, false, 0)]
    [TestCase(true, false, 1)]
    [TestCase(false, true, 1)]
    [TestCase(true, true, 1)]
    public async Task NavMenu_Should_ShowTeamsAndVendorsLinkOnlyWhenEitherFlagIsOn(
        bool teamManagement,
        bool vendorManagement,
        int expectedCount)
    {
        var flags = new StubFeatureFlags(vendorManagement: vendorManagement)
            .With(FeatureFlagNames.TeamManagement, teamManagement);
        await using var ctx = FeatureFlagTestContext.CreateNavContext(flags);

        var menu = ctx.Render<NavMenu>();

        menu.FindAll($"[data-testid='{NavMenu.Elements.TeamsAndVendors}']").Count.ShouldBe(expectedCount);
    }

    [Test]
    public async Task TeamsAndVendors_Should_HideTeamsAndSkipQueries_When_TeamManagementIsOff()
    {
        var bus = new TeamsAndVendorsBus();
        var flags = new StubFeatureFlags(vendorManagement: true).With(FeatureFlagNames.TeamManagement, false);
        var page = TeamsAndVendorsPageContext.Create().WithBus(bus).WithFeatureFlags(flags);
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.Markup.ShouldNotContain("No teams found");
        component.Markup.ShouldContain("No vendors found");
        bus.SummaryQueriesSent.ShouldBe(0);
        bus.VendorsQueriesSent.ShouldBe(1);
    }

    [Test]
    public async Task TeamsAndVendors_Should_ShowUnavailable_When_BothTeamsAndVendorsAreOff()
    {
        var bus = new TeamsAndVendorsBus();
        var flags = new StubFeatureFlags(vendorManagement: false).With(FeatureFlagNames.TeamManagement, false);
        var page = TeamsAndVendorsPageContext.Create().WithBus(bus).WithFeatureFlags(flags);
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.Find("[data-testid='teams-unavailable']").TextContent.ShouldContain("Teams & Vendors is unavailable");
        bus.SummaryQueriesSent.ShouldBe(0);
        bus.VendorsQueriesSent.ShouldBe(0);
    }

    [Test]
    public async Task TeamsAndVendors_Should_RenderTeamsAndVendors_When_BothFlagsAreOn()
    {
        var bus = new TeamsAndVendorsBus();
        var flags = new StubFeatureFlags(vendorManagement: true).With(FeatureFlagNames.TeamManagement, true);
        var page = TeamsAndVendorsPageContext.Create().WithBus(bus).WithFeatureFlags(flags);
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.Markup.ShouldContain("No teams found");
        component.Markup.ShouldContain("No vendors found");
        bus.SummaryQueriesSent.ShouldBe(1);
        bus.VendorsQueriesSent.ShouldBe(1);
    }

    [Test]
    public async Task WorkOrderSearch_Should_HideWave2ControlsAndSkipSavedViewsQuery_When_FlagsAreOff()
    {
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-801").WithTitle("Door").Build();
        var bus = FeatureFlagTestContext.CreateCountingBus(order);
        var flags = new StubFeatureFlags()
            .With(FeatureFlagNames.WaitingOnVendor, false)
            .With(FeatureFlagNames.SavedSearchViews, false)
            .With(FeatureFlagNames.BulkActions, false)
            .With(FeatureFlagNames.CsvExport, false);
        await using var ctx = WorkOrderSearchPageBuilder.Create().WithBus(bus).WithFeatureFlags(flags).Build();

        var component = ctx.Render<WorkOrderSearch>();

        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.ExportButton}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.SavedViewsButton}']").ShouldBeEmpty();
        component.FindAll($"#{WorkOrderSearch.Elements.WaitingOnVendorOnlyToggle}").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.SelectAllCheckbox}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderSearch.Elements.RowCheckbox}{order.Number}']").ShouldBeEmpty();
        bus.SentTypes.ShouldNotContain(typeof(SavedSearchViewsQuery));
    }

    [Test]
    public async Task WorkOrderSearch_Should_ShowWave2Controls_When_FlagsAreOn()
    {
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-802").WithTitle("Lamp").Build();
        var bus = FeatureFlagTestContext.CreateCountingBus(order);
        await using var ctx = WorkOrderSearchPageBuilder.Create().WithBus(bus).WithFeatureFlags(new StubFeatureFlags()).Build();

        var component = ctx.Render<WorkOrderSearch>();

        component.Find($"[data-testid='{WorkOrderSearch.Elements.ExportButton}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderSearch.Elements.SavedViewsButton}']").ShouldNotBeNull();
        component.Find($"#{WorkOrderSearch.Elements.WaitingOnVendorOnlyToggle}").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderSearch.Elements.SelectAllCheckbox}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderSearch.Elements.RowCheckbox}{order.Number}']").ShouldNotBeNull();
        bus.SentTypes.ShouldContain(typeof(SavedSearchViewsQuery));
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task WorkOrderBulkActionBar_Should_ShowOrHideExportSelected_BasedOnShowExport(
        bool showExport,
        int expectedCount)
    {
        await using var ctx = new BunitContext();

        var bar = ctx.Render<WorkOrderBulkActionBar>(p => p
            .Add(x => x.SelectedCount, 2)
            .Add(x => x.ShowExport, showExport));

        bar.FindAll($"[data-testid='{WorkOrderBulkActionBar.Elements.BulkExportSelected}']").Count.ShouldBe(expectedCount);
    }

    [Test]
    public void BulkActionService_ChangeStatusOptions_Should_RespectWaitingOnVendorToggle()
    {
        var worker = EmployeeBuilder.Create("worker").WithRole("Tech", false, true).Build();
        var order = WorkOrderBuilder.Create().WithStatus(WorkOrderStatus.InProgress).AssignedTo(worker).Build();

        var withoutVendor = WorkOrderBulkActionService.ChangeStatusOptions([order], worker, includeWaitingOnVendor: false);
        var withVendor = WorkOrderBulkActionService.ChangeStatusOptions([order], worker, includeWaitingOnVendor: true);

        withoutVendor.ShouldNotContain(InProgressToWaitingOnVendorCommand.Name);
        withoutVendor.ShouldContain(InProgressToCompleteCommand.Name);
        withVendor.ShouldContain(InProgressToWaitingOnVendorCommand.Name);
    }

    [Test]
    public async Task WorkOrderManage_Should_HideAttachmentsDictationSpeakAndWaitingOnVendor_When_FlagsAreOff()
    {
        var user = EmployeeBuilder.Create("worker").WithRole("Tech", true, true).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-803").WithTitle("Valve")
            .WithStatus(WorkOrderStatus.InProgress).CreatedBy(user).AssignedTo(user).Build();
        var attachment = WorkOrderManageSteps.Attachment(order.Id, "photo.jpg", user);
        var flags = new StubFeatureFlags()
            .With(FeatureFlagNames.WorkOrderAttachments, false)
            .With(FeatureFlagNames.VoiceDictation, false)
            .With(FeatureFlagNames.SpeechReadAloud, false)
            .With(FeatureFlagNames.WaitingOnVendor, false);
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).Editing(order)
            .WithAttachments(attachment).WithFeatureFlags(flags).WithLooseJsInterop();
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.FindAll($"[data-testid='{WorkOrderManage.Elements.AttachmentsSection}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.DictateTitle}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.DictateDescription}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.SpeakTitle}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.SpeakDescription}']").ShouldBeEmpty();
        component.FindAll($"[data-testid='{WorkOrderManage.Elements.CommandButton}{InProgressToWaitingOnVendorCommand.Name}']").ShouldBeEmpty();
        component.Find($"[data-testid='{WorkOrderManage.Elements.CommandButton}{InProgressToCompleteCommand.Name}']").ShouldNotBeNull();
    }

    [Test]
    public async Task WorkOrderManage_Should_ShowAttachmentsDictationSpeakAndWaitingOnVendor_When_FlagsAreOn()
    {
        var user = EmployeeBuilder.Create("worker").WithRole("Tech", true, true).Build();
        var order = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber("WO-804").WithTitle("Boiler")
            .WithStatus(WorkOrderStatus.InProgress).CreatedBy(user).AssignedTo(user).Build();
        var attachment = WorkOrderManageSteps.Attachment(order.Id, "manual.pdf", user);
        var page = WorkOrderManagePageContext.Create().SignedInAs(user).Editing(order)
            .WithAttachments(attachment).WithFeatureFlags(new StubFeatureFlags()).WithLooseJsInterop();
        await using var ctx = page.Build();

        var component = page.Render(ctx);

        component.Find($"[data-testid='{WorkOrderManage.Elements.AttachmentsSection}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.DictateTitle}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.DictateDescription}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.SpeakTitle}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.SpeakDescription}']").ShouldNotBeNull();
        component.Find($"[data-testid='{WorkOrderManage.Elements.CommandButton}{InProgressToWaitingOnVendorCommand.Name}']").ShouldNotBeNull();
    }

    [Test]
    public async Task WorkOrderPrint_Should_HideAttachmentsAndSkipQuery_When_AttachmentsFlagIsOff()
    {
        var bus = new PrintAttachmentBus();
        var flags = new StubFeatureFlags().With(FeatureFlagNames.WorkOrderAttachments, false);
        await using var ctx = FeatureFlagTestContext.CreatePrintContext(bus, flags);

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Number, "WO-805"));

        component.FindAll("#print-attachments-heading").ShouldBeEmpty();
        bus.AttachmentQueries.ShouldBe(0);
    }

    [Test]
    public async Task WorkOrderPrint_Should_ShowAttachments_When_AttachmentsFlagIsOn()
    {
        var bus = new PrintAttachmentBus();
        await using var ctx = FeatureFlagTestContext.CreatePrintContext(bus, new StubFeatureFlags());

        var component = ctx.Render<WorkOrderPrint>(p => p.Add(x => x.Number, "WO-806"));

        component.Find("#print-attachments-heading").TextContent.ShouldBe("Attachments");
        component.Find($"[data-testid='{WorkOrderPrint.Elements.AttachmentFileName}']").TextContent.ShouldBe("spec.pdf");
        bus.AttachmentQueries.ShouldBe(1);
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task Reports_Should_ShowOrHideExportButton_When_CsvExportFlagChanges(
        bool csvExportEnabled,
        int expectedButtons)
    {
        await using var ctx = FeatureFlagTestContext.CreateAuthContext(new StubBus(), new StubFeatureFlags().With(FeatureFlagNames.CsvExport, csvExportEnabled));

        var component = ctx.Render<CascadingAuthenticationState>(p => p.AddChildContent<Reports>());

        component.FindAll($"[data-testid='{Reports.Elements.ExportButton}']").Count.ShouldBe(expectedButtons);
        component.Find($"[data-testid='{Reports.Elements.SummaryCardStatus}']").ShouldNotBeNull();
    }

    [Test]
    public async Task McpTools_CreateDatedWorkOrders_Should_SurfaceFeatureDisabledThroughFilter()
    {
        var filter = FeatureDisabledToolFilter.Create(async (_, _) =>
        {
            var text = await WorkOrderTools.CreateDatedWorkOrders(
                new ThrowingDatedBus(),
                TimeProvider.System,
                "jpalermo",
                "gwillie",
                "Check",
                "Check boiler",
                "2026-12-05");
            return new CallToolResult { Content = [new TextContentBlock { Text = text }] };
        });

        var result = await filter(null!, CancellationToken.None);

        result.IsError.ShouldBe(true);
        result.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text
            .ShouldContain(FeatureFlagNames.DatedWorkOrders);
    }

    private sealed class PrintAttachmentBus() : Bus(null!)
    {
        public int AttachmentQueries { get; private set; }

        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderByNumberQuery query)
            {
                var wo = WorkOrderBuilder.Create().WithId(Guid.NewGuid()).WithNumber(query.Number).WithTitle("Roof").Build();
                return Task.FromResult((TResponse)(object)wo);
            }

            if (request is WorkOrderAttachmentsQuery)
            {
                AttachmentQueries++;
                var user = EmployeeBuilder.Create("uploader").Build();
                return Task.FromResult((TResponse)(object)new[] { WorkOrderManageSteps.Attachment(Guid.NewGuid(), "spec.pdf", user) });
            }

            throw new NotImplementedException(request.GetType().Name);
        }
    }

    private sealed class ThrowingDatedBus() : Bus(null!)
    {
        public override Task<TResponse> Send<TResponse>(IRequest<TResponse> request) =>
            throw new FeatureDisabledException(FeatureFlagNames.DatedWorkOrders, nameof(CreateDatedWorkOrdersCommand));
    }
}
