using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Uno.Extensions.Reactive;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>MVUX presentation model for Teams &amp; Vendors.</summary>
public partial record TeamsAndVendorsModel(IBus Bus, IFeatureFlags Flags)
{
    /// <summary>Reactive feed loading feature-gated workload, team, and vendor data.</summary>
    public IFeed<TeamsAndVendorsSnapshot> Data => Feed.Async(async ct =>
    {
        var teamEnabled = await Flags.IsEnabledAsync(FeatureFlagNames.TeamManagement);
        var vendorEnabled = await Flags.IsEnabledAsync(FeatureFlagNames.VendorManagement);
        EmployeeWorkLoadSummary[] workloads = teamEnabled
            ? (await Bus.Send(new EmployeeWorkLoadSummaryQuery())).Where(s => s.Employee.CanFulfillWorkOrder()).ToArray()
            : [];
        Team[] teams = teamEnabled ? await Bus.Send(new TeamsQuery()) : [];
        Vendor[] vendors = vendorEnabled ? await Bus.Send(new VendorsQuery()) : [];
        return new TeamsAndVendorsSnapshot
        {
            TeamManagementEnabled = teamEnabled,
            VendorManagementEnabled = vendorEnabled,
            Workloads = workloads,
            Teams = teams,
            Vendors = vendors
        };
    });
}
