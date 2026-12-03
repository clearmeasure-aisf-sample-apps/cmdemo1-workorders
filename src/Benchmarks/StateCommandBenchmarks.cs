using BenchmarkDotNet.Attributes;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Services.Impl;

namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// Benchmarks the state-command resolution for a draft work order owned by the current user, and
/// the status lookup by code.
/// </summary>
[MemoryDiagnoser]
public class StateCommandBenchmarks
{
    private WorkOrder? order;
    private Employee? user;

    /// <summary>
    /// Builds a draft work order whose creator is the current user.
    /// </summary>
    [GlobalSetup]
    public void BuildFixture()
    {
        order = WorkOrderData.BuildWorkOrders(1)[0];
        order.Status = WorkOrderStatus.Draft;
        user = order.Creator;
    }

    /// <summary>
    /// Resolves the valid state commands for the draft order owned by the current user, and returns their count.
    /// </summary>
    [Benchmark]
    public int GetValidCommands()
    {
        var commands = new StateCommandList().GetValidStateCommands(order!, user!);
        return commands.Length;
    }

    /// <summary>
    /// Looks up the status from its three-letter code "IPG".
    /// </summary>
    [Benchmark]
    public WorkOrderStatus FromCode()
    {
        return WorkOrderStatus.FromCode("IPG");
    }
}
