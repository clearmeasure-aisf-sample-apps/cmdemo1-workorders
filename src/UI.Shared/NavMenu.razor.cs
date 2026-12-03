using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Palermo.BlazorMvc;

namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>
/// Sidebar navigation: Workspace, My Queue (with count badges from
/// <see cref="WorkOrderSearchSummaryQuery"/>) and Administration sections.
/// </summary>
public partial class NavMenu : AppComponentBase,
    IListener<UserLoggedInEvent>, IListener<UserLoggedOutEvent>, IListener<WorkOrderChangedEvent>
{
    [Inject] public IUserSession UserSession { get; set; } = null!;

    [Inject] private NavigationManager Navigation { get; set; } = null!;

    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    private Employee? CurrentUser { get; set; }

    private WorkOrderSearchSummary? Summary { get; set; }

    private bool _buildingManagementEnabled;
    private bool _reportsEnabled;
    private bool _slaHealthCardEnabled;
    private bool _teamsOrVendorsEnabled;
    private bool _aiAssistantEnabled;

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        await SetCurrentUser();
        await LoadSummaryAsync();
        await LoadFeatureFlagsAsync();
    }

    private async Task LoadFeatureFlagsAsync()
    {
        _buildingManagementEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.BuildingManagement);
        _reportsEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.Reports);
        _slaHealthCardEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.SlaHealthCard);
        _teamsOrVendorsEnabled = await IsAnyEnabledAsync(FeatureFlagNames.TeamManagement, FeatureFlagNames.VendorManagement);
        _aiAssistantEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.AiAssistant);
    }

    private async Task<bool> IsAnyEnabledAsync(string first, string second)
    {
        var firstEnabled = await FeatureFlags.IsEnabledAsync(first);
        var secondEnabled = await FeatureFlags.IsEnabledAsync(second);
        return firstEnabled || secondEnabled;
    }

    private async Task SetCurrentUser()
    {
        CurrentUser = await UserSession.GetCurrentUserAsync();
    }

    private async Task LoadSummaryAsync()
    {
        Summary = CurrentUser == null
            ? null
            : await Bus.Send(new WorkOrderSearchSummaryQuery(CurrentUser.UserName));
    }

    private bool IsActive(string href) => NavQueueMatcher.IsActive(Navigation.Uri, Navigation.BaseUri, href);

    private string LinkClass(string href, bool danger) =>
        "nav-link" + (danger ? " nav-link--danger" : string.Empty) + (IsActive(href) ? " active" : string.Empty);

    private string? AriaCurrent(string href) => IsActive(href) ? "page" : null;

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(StateHasChanged);

    public void Handle(UserLoggedInEvent theEvent)
    {
        InvokeAsync(async () =>
        {
            await SetCurrentUser();
            await LoadSummaryAsync();
            await LoadFeatureFlagsAsync();
            StateHasChanged();
        });
    }

    public void Handle(UserLoggedOutEvent theEvent)
    {
        CurrentUser = null;
        Summary = null;
        StateHasChanged();
    }

    public void Handle(WorkOrderChangedEvent theEvent)
    {
        InvokeAsync(async () =>
        {
            await LoadSummaryAsync();
            StateHasChanged();
        });
    }

    public override void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
        base.Dispose();
    }
}
