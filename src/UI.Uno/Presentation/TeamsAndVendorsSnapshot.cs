using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Snapshot of workload summaries, teams, and vendors for the admin page.</summary>
public sealed record TeamsAndVendorsSnapshot
{
    /// <summary>True when team management is enabled.</summary>
    public bool TeamManagementEnabled { get; init; }

    /// <summary>True when vendor management is enabled.</summary>
    public bool VendorManagementEnabled { get; init; }

    /// <summary>Assignable employee workload summaries.</summary>
    public EmployeeWorkLoadSummary[] Workloads { get; init; } = [];

    /// <summary>Configured church teams.</summary>
    public Team[] Teams { get; init; } = [];

    /// <summary>Configured maintenance vendors.</summary>
    public Vendor[] Vendors { get; init; } = [];
}
