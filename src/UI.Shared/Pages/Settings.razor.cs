using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

[Route("/settings")]
[Authorize]
public partial class Settings : AppComponentBase
{
    [Inject]
    private ThemePreferenceService Theme { get; set; } = null!;

    [Inject]
    private IFeatureFlags FeatureFlags { get; set; } = null!;

    private bool _darkModeEnabled;

    public enum Elements
    {
        DarkModeSwitch,
        SettingsSubtitle,
        DarkModeStatus
    }

    protected override async Task OnInitializedAsync()
    {
        _darkModeEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.DarkMode);
        if (_darkModeEnabled)
        {
            await Theme.InitializeAsync();
        }
    }

    private async Task OnDarkModeChanged(ChangeEventArgs e)
    {
        var enabled = e.Value is true;
        await Theme.SetDarkModeAsync(enabled);
        await InvokeAsync(StateHasChanged);
    }
}
