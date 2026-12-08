using Bunit;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Palermo.BlazorMvc;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class WorkOrderIntakeBoxTests
{
    private static string Id(WorkOrderIntakeBox.Elements element) => $"[data-testid='{element}']";

    [Test]
    public void ShouldBeHiddenWhenTheParserIsNotConfigured()
    {
        using var ctx = CreateContext(new IntakeBus { Available = false });

        var component = ctx.Render<WorkOrderIntakeBox>();

        component.FindAll(Id(WorkOrderIntakeBox.Elements.IntakeBox)).ShouldBeEmpty();
    }

    [Test]
    public void ShouldBeHiddenWhenTheAiAssistantFlagIsOff()
    {
        var flags = new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, false);
        using var ctx = CreateContext(new IntakeBus(), flags);

        var component = ctx.Render<WorkOrderIntakeBox>();

        component.FindAll(Id(WorkOrderIntakeBox.Elements.IntakeBox)).ShouldBeEmpty();
    }

    [Test]
    public void ShouldBeHiddenWhenTheAvailabilityCheckFails()
    {
        using var ctx = CreateContext(new IntakeBus { FailAvailability = true });

        var component = ctx.Render<WorkOrderIntakeBox>();

        component.FindAll(Id(WorkOrderIntakeBox.Elements.IntakeBox)).ShouldBeEmpty();
    }

    [Test]
    public void ShouldDisableTheButtonUntilSomethingIsTyped()
    {
        using var ctx = CreateContext(new IntakeBus());
        var component = ctx.Render<WorkOrderIntakeBox>();

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeButton)).HasAttribute("disabled").ShouldBeTrue();
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeInput)).Input("The sink leaks");

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeButton)).HasAttribute("disabled").ShouldBeFalse();
    }

    [Test]
    public void ShouldPassTheParsedDraftToTheFormAndShowTheLatency()
    {
        var bus = new IntakeBus();
        WorkOrderIntakeDraft? received = null;
        using var ctx = CreateContext(bus);
        var component = ctx.Render<WorkOrderIntakeBox>(p => p.Add(c => c.OnDraft, (WorkOrderIntakeDraft d) => received = d));
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeInput)).Input("The sink in room 12 leaks");

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeButton)).Click();

        bus.LastText.ShouldBe("The sink in room 12 leaks");
        received.ShouldNotBeNull().Title.ShouldBe("Leaking sink");
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeStatus)).TextContent.ShouldContain("Form filled");
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeLatency)).TextContent.ShouldEndWith(" s");
    }

    [Test]
    public void ShouldTellThePersonWhenTheParserGivesNothingAndLeaveTheFormAlone()
    {
        var bus = new IntakeBus { Draft = null };
        var called = false;
        using var ctx = CreateContext(bus);
        var component = ctx.Render<WorkOrderIntakeBox>(p => p.Add(c => c.OnDraft, (WorkOrderIntakeDraft _) => called = true));
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeInput)).Input("zzz");

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeButton)).Click();

        called.ShouldBeFalse();
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeStatus)).TextContent.ShouldContain("could not be read");
    }

    [Test]
    public void ShouldTreatAParserFailureAsNoDraft()
    {
        using var ctx = CreateContext(new IntakeBus { FailParse = true });
        var component = ctx.Render<WorkOrderIntakeBox>();
        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeInput)).Input("The sink leaks");

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeButton)).Click();

        component.Find(Id(WorkOrderIntakeBox.Elements.IntakeStatus)).TextContent.ShouldContain("could not be read");
    }

    private static BunitContext CreateContext(IBus bus, global::ClearMeasure.Bootcamp.UI.Shared.Services.IFeatureFlags? flags = null)
    {
        var ctx = new BunitContext();
        ctx.Services.AddLogging();
        ctx.Services.AddSingleton(bus);
        ctx.Services.AddSingleton<IUiBus>(new StubUiBus());
        ctx.Services.AddSingleton(flags ?? new StubFeatureFlags().With(FeatureFlagNames.AiAssistant, true));
        return ctx;
    }

    private sealed class IntakeBus : IBus
    {
        public bool Available { get; init; } = true;
        public bool FailAvailability { get; init; }
        public bool FailParse { get; init; }
        public string? LastText { get; private set; }

        public WorkOrderIntakeDraft? Draft { get; init; } = new()
        {
            Title = "Leaking sink",
            Description = "The sink leaks.",
            RoomNumber = "12",
            Category = "Plumbing"
        };

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            if (request is WorkOrderIntakeAvailableQuery)
            {
                return FailAvailability
                    ? throw new InvalidOperationException("no parser")
                    : Task.FromResult((TResponse)(object)Available);
            }

            var query = (WorkOrderIntakeQuery)(object)request;
            LastText = query.Request;
            return FailParse
                ? throw new InvalidOperationException("model down")
                : Task.FromResult((TResponse)(object)new WorkOrderIntakeResult(Draft));
        }

        public Task<object?> Send(object request) => Task.FromResult<object?>(null);

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}
