using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

[Route("/admin/teams")]
[Authorize]
public partial class TeamsAndVendors : AppComponentBase
{
    private bool _teamManagementEnabled;
    private bool _vendorManagementEnabled;

    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    private bool IsUnavailable => !_teamManagementEnabled && !_vendorManagementEnabled;
}
