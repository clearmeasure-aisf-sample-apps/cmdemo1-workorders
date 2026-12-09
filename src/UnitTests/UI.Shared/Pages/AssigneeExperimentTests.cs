using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class AssigneeExperimentTests
{
    [Test]
    public async Task LoadPickerOptionsAsync_Should_LeaveVariantNull_When_ExperimentDisabled()
    {
        var experiment = NewExperiment(WithFulfiller("fulfiller-1"));

        var options = await experiment.LoadPickerOptionsAsync("fulfiller-1", experimentEnabled: false, teamManagementEnabled: false);

        experiment.Variant.ShouldBeNull();
        options.ShouldNotBeEmpty();
    }

    [Test]
    public async Task LoadPickerOptionsAsync_Should_ResolveVariant_When_ExperimentEnabled()
    {
        var experiment = NewExperiment(WithFulfiller("fulfiller-1"));

        await experiment.LoadPickerOptionsAsync("fulfiller-1", experimentEnabled: true, teamManagementEnabled: false);

        new[] { ExperimentAssignment.VariantA, ExperimentAssignment.VariantB }.ShouldContain(experiment.Variant);
    }

    [Test]
    public void LogExposure_Should_NotThrow_When_VariantIsNull()
    {
        var experiment = NewExperiment(new StubExperimentBus());

        Should.NotThrow(experiment.LogExposure);
        experiment.Variant.ShouldBeNull();
    }

    [Test]
    public void LogConversion_Should_NotThrow_When_CommandIsNotAssign()
    {
        var experiment = NewExperiment(new StubExperimentBus());

        Should.NotThrow(() => experiment.LogConversion(ObjectMother.DraftWorkOrder(), "Reject"));
    }

    [Test]
    public async Task LogConversion_Should_NotThrow_When_CommandIsAssign()
    {
        var experiment = NewExperiment(WithFulfiller("fulfiller-1"));
        await experiment.LoadPickerOptionsAsync("fulfiller-1", experimentEnabled: true, teamManagementEnabled: false);
        experiment.LogExposure();

        Should.NotThrow(() => experiment.LogConversion(ObjectMother.DraftWorkOrder(), DraftToAssignedCommand.Name));
    }

    private static StubExperimentBus WithFulfiller(string userName) =>
        new(ObjectMother.Fulfiller(userName));

    private static AssigneeExperiment NewExperiment(IBus bus) =>
        new(bus, TimeProvider.System, NullLogger.Instance);

    private sealed class StubExperimentBus(params Employee[] employees) : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
        {
            object result = request switch
            {
                EmployeeGetAllQuery => employees,
                EmployeeWorkLoadSummaryQuery => Array.Empty<EmployeeWorkLoadSummary>(),
                _ => throw new NotSupportedException(request.GetType().Name)
            };
            return Task.FromResult((TResponse)result);
        }

        public Task<object?> Send(object request) => throw new NotSupportedException();

        public Task Publish(INotification notification) => Task.CompletedTask;
    }
}
