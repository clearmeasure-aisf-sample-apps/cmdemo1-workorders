using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Browser display settings page wired to <see cref="UnoThemeState"/>.</summary>
public sealed partial class SettingsPage : UserControl
{
    private readonly UnoThemeState _theme;
    private readonly IFeatureFlags _flags;
    private bool _suppressToggle;

    /// <summary>Creates the settings page.</summary>
    public SettingsPage(IServiceProvider services)
    {
        InitializeComponent();
        _theme = services.GetRequiredService<UnoThemeState>();
        _flags = services.GetRequiredService<IFeatureFlags>();
        BrowserInterop.SetTitle("Settings - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var enabled = await _flags.IsEnabledAsync(FeatureFlagNames.DarkMode);
        DarkModePanel.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        DarkModeUnavailableText.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
        if (!enabled) return;

        _suppressToggle = true;
        DarkModeSwitch.IsOn = _theme.IsDarkMode;
        _suppressToggle = false;
        UpdateStatus();
    }

    private async void OnDarkModeToggled(object sender, RoutedEventArgs e)
    {
        if (_suppressToggle) return;
        await _theme.SetDarkModeAsync(DarkModeSwitch.IsOn);
        UpdateStatus();
    }

    private void UpdateStatus() =>
        DarkModeStatusText.Text = _theme.IsDarkMode ? "Dark mode is on." : "Dark mode is off.";
}
