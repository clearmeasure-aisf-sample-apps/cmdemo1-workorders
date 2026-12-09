using Microsoft.UI.Xaml;
using Uno.Extensions.Toolkit;

namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>Synchronizes Material light/dark theme via <see cref="IThemeService"/> and persists choice in browser storage.</summary>
public sealed class UnoThemeState
{
    private const string StorageKey = "bootcamp.theme";
    private IThemeService? _themeService;
    private FrameworkElement? _root;

    /// <summary>True when dark mode is active.</summary>
    public bool IsDarkMode { get; private set; }

    /// <summary>Raised whenever the theme changes.</summary>
    public event Action? ThemeChanged;

    /// <summary>Binds the theme state to the root visual element and Uno theme service.</summary>
    public async Task AttachAsync(FrameworkElement root, IThemeService? themeService)
    {
        _root = root;
        _themeService = themeService;
        var saved = BrowserInterop.GetStorage(StorageKey);
        IsDarkMode = string.Equals(saved, "dark", StringComparison.OrdinalIgnoreCase);
        root.Loaded += (_, _) => _ = ApplyThemeAsync(IsDarkMode);
        await ApplyThemeAsync(IsDarkMode);
    }

    /// <summary>Switches between light and dark mode and persists the choice.</summary>
    public async Task SetDarkModeAsync(bool dark)
    {
        IsDarkMode = dark;
        BrowserInterop.SetStorage(StorageKey, dark ? "dark" : "light");
        await ApplyThemeAsync(dark);
        ThemeChanged?.Invoke();
    }

    private async Task ApplyThemeAsync(bool dark)
    {
        if (_root is not null)
        {
            _root.RequestedTheme = dark ? ElementTheme.Dark : ElementTheme.Light;
            if (_root.XamlRoot is not null)
            {
                SystemThemeHelper.SetRootTheme(_root.XamlRoot, dark);
            }
        }

        if (_themeService is not null)
        {
            try
            {
                await _themeService.SetThemeAsync(dark ? AppTheme.Dark : AppTheme.Light);
            }
            catch (Exception)
            {
                // RequestedTheme already updated the visual tree directly.
            }
        }
    }
}
