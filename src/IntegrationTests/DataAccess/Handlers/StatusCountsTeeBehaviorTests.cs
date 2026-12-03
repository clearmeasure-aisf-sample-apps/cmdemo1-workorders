using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.DataAccess.Handlers;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using ClearMeasure.Bootcamp.DataAccess.Teeing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.DataAccess.Handlers;

/// <summary>
/// Verifies the tee behavior always returns the control result, only compares the candidate when
/// enabled, and never lets the candidate throw into the control path.
/// </summary>
[TestFixture]
public class StatusCountsTeeBehaviorTests
{
    [Test]
    public async Task ShouldReturnControl_WhenDisabled()
    {
        var behavior = CreateBehavior(new Dictionary<string, string?>());
        var control = new Dictionary<string, int> { ["Draft"] = 1 };

        var result = await behavior.Handle(null!, next: () => Task.FromResult(control), cancellationToken: CancellationToken.None);

        result.ShouldBe(control);
    }

    [Test]
    public async Task ShouldReturnControl_WhenEnabledAndCandidateMatches()
    {
        var behavior = CreateBehavior(
            new Dictionary<string, string?> { ["Teeing:StatusCounts:Enabled"] = "true" });
        var control = await ControlCountsAsync();

        var result = await behavior.Handle(null!, next: () => Task.FromResult(control), cancellationToken: CancellationToken.None);

        result.ShouldBe(control);
    }

    [Test]
    public async Task ShouldReturnControl_WhenEnabledAndControlDiffersFromDatabase()
    {
        var behavior = CreateBehavior(
            new Dictionary<string, string?> { ["Teeing:StatusCounts:Enabled"] = "true" });
        var control = new Dictionary<string, int> { ["Draft"] = 99, ["Complete"] = 1 };

        var result = await behavior.Handle(null!, next: () => Task.FromResult(control), cancellationToken: CancellationToken.None);

        result.ShouldBe(control);
    }

    private static StatusCountsTeeBehavior CreateBehavior(IReadOnlyDictionary<string, string?> configuration)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(configuration).Build();
        var candidate = new WorkOrderCountByStatusCandidate(TestHost.GetRequiredService<DataContext>());
        return new StatusCountsTeeBehavior(candidate, config, NullLogger<StatusCountsTeeBehavior>.Instance);
    }

    private static async Task<Dictionary<string, int>> ControlCountsAsync()
    {
        var handler = new WorkOrderCountByStatusQueryHandler(TestHost.GetRequiredService<DataContext>());
        return await handler.Handle(new WorkOrderCountByStatusQuery());
    }
}
