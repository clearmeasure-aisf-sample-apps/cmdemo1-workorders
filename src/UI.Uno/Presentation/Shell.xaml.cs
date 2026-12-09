using System.Reflection;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Application shell hosting the Material NavigationView, top bar, notifications, footer and active page.</summary>
public sealed partial class Shell : UserControl
{
    private readonly IServiceProvider _services;
    private readonly IBus _bus;
    private readonly IUserSession _userSession;
    private readonly IFeatureFlags _featureFlags;
    private readonly AppRouter _router;
    private readonly UnoThemeState _theme;
    private readonly TimeProvider _clock;
    private readonly WorkOrderChangeHub _changeHub;
    private bool _suppressNav;
    private Employee? _currentUser;

    /// <summary>Creates the shell bound to application DI services.</summary>
    public Shell(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
        _bus = services.GetRequiredService<IBus>();
        _userSession = services.GetRequiredService<IUserSession>();
        _featureFlags = services.GetRequiredService<IFeatureFlags>();
        _router = services.GetRequiredService<AppRouter>();
        _theme = services.GetRequiredService<UnoThemeState>();
        _clock = services.GetRequiredService<TimeProvider>();
        _changeHub = services.GetRequiredService<WorkOrderChangeHub>();

        _router.Navigated += OnRouterNavigated;
        _userSession.AuthenticationStateChanged += OnAuthChanged;
        _theme.ThemeChanged += UpdateThemeButtonLabel;
        _changeHub.WorkOrderChanged += OnWorkOrderChanged;
        Loaded += (_, _) => BrowserInterop.EnableAccessibility();
    }

    private void OnWorkOrderChanged(WorkOrderChangedEvent changed)
    {
        _ = RefreshChromeDataAsync();
    }

    /// <summary>Loads initial auth state, routes to the browser URL immediately, and refreshes chrome metadata.</summary>
    public async Task InitializeAsync()
    {
        var initialUrl = _router.ReadInitialUrl();
        NavigateToRoute(initialUrl);
        await RefreshChromeDataAsync();
        _ = LoadFooterAsync();
    }

    private void OnAuthChanged() => _ = RefreshChromeDataAsync();

    private async Task RefreshChromeDataAsync()
    {
        var username = await _userSession.GetCurrentUserNameAsync();
        _currentUser = string.IsNullOrEmpty(username) ? null : await SafeGetCurrentUserAsync();
        UpdateAuthChrome(username);
        await UpdateFeatureChromeAsync(username);
        await RebuildNavItemsAsync();
        await RefreshSlaAndNotificationsAsync(username);
    }

    private async Task<Employee?> SafeGetCurrentUserAsync()
    {
        try
        {
            return await _userSession.GetCurrentUserAsync();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void UpdateAuthChrome(string? username)
    {
        var signedIn = !string.IsNullOrEmpty(username);
        LoginLinkButton.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        UserMenuButton.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        if (!signedIn)
        {
            return;
        }

        var welcome = $"Welcome {(_currentUser?.MiddleName is { Length: > 0 } ? _currentUser.GetFullName() : username)}!";
        WelcomeText.Text = welcome;
        FlyoutWelcomeText.Text = welcome;
        UserFullNameText.Text = _currentUser?.GetFullName() ?? username ?? "";
        UserRolesText.Text = UserDisplay.Roles(_currentUser);
        AutomationProperties.SetName(UserMenuButton, welcome);
    }

    private async Task UpdateFeatureChromeAsync(string? username)
    {
        var signedIn = !string.IsNullOrEmpty(username);
        var darkMode = await _featureFlags.IsEnabledAsync(FeatureFlagNames.DarkMode);
        var aiAssistant = await _featureFlags.IsEnabledAsync(FeatureFlagNames.AiAssistant);
        var globalSearch = await _featureFlags.IsEnabledAsync(FeatureFlagNames.GlobalSearch);
        var notifications = await _featureFlags.IsEnabledAsync(FeatureFlagNames.NotificationsPanel);

        DarkModeButton.Visibility = darkMode ? Visibility.Visible : Visibility.Collapsed;
        HelpButton.Visibility = aiAssistant ? Visibility.Visible : Visibility.Collapsed;
        FooterHelpButton.Visibility = aiAssistant ? Visibility.Visible : Visibility.Collapsed;
        GlobalSearchInput.Visibility = signedIn && globalSearch ? Visibility.Visible : Visibility.Collapsed;
        NotificationsButton.Visibility = signedIn && notifications ? Visibility.Visible : Visibility.Collapsed;
        UpdateThemeButtonLabel();
    }

    private void UpdateThemeButtonLabel()
    {
        var label = _theme.IsDarkMode ? "Switch to light mode" : "Switch to dark mode";
        DarkModeButton.Content = _theme.IsDarkMode ? "Light" : "Dark";
        AutomationProperties.SetName(DarkModeButton, label);
    }

    private async Task RebuildNavItemsAsync()
    {
        WorkOrderSearchSummary? summary = null;
        if (_currentUser is not null)
        {
            try
            {
                summary = await _bus.Send(new WorkOrderSearchSummaryQuery(_currentUser.UserName));
            }
            catch (Exception)
            {
                summary = null;
            }
        }

        var items = await ShellChromeBuilder.BuildNavItemsAsync(_currentUser, summary, _featureFlags);
        _suppressNav = true;
        NavView.MenuItems.Clear();
        foreach (var item in items)
        {
            NavView.MenuItems.Add(item);
        }

        _suppressNav = false;
    }

    private async Task RefreshSlaAndNotificationsAsync(string? username)
    {
        if (string.IsNullOrEmpty(username))
        {
            SlaHealthHost.Visibility = Visibility.Collapsed;
            return;
        }

        await ShellChromeBuilder.PopulateSlaCardAsync(SlaHealthHost, _bus, _featureFlags);
        await ShellChromeBuilder.PopulateNotificationsAsync(
            new NotificationsChromeTarget(NotificationsBadgeText, NotificationsContent, _router),
            _bus, _featureFlags, username);
    }

    private async Task LoadFooterAsync()
    {
        CopyrightText.Text = $"© {_clock.GetUtcNow().Year} Clear Measure";
        SoftwareVersionText.Text = Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";
        var deployment = DeploymentIdentity.Unreported;
        try
        {
            deployment = await _bus.Send(new DeploymentIdentityQuery());
        }
        catch (Exception)
        {
            deployment = DeploymentIdentity.Unreported;
        }

        GitShaText.Text = deployment.ShortSha ?? "unknown";
        EnvironmentNameText.Text = deployment.EnvironmentName;
    }

    private void OnRouterNavigated(string url) => NavigateToRoute(url);

    private void NavigateToRoute(string url)
    {
        var path = AppRouter.ExtractPath(url);
        var query = AppRouter.ParseQuery(url);
        var isPrint = path.StartsWith("/workorder/print", StringComparison.OrdinalIgnoreCase);
        NavView.IsPaneVisible = !isPrint;
        FooterBorder.Visibility = isPrint ? Visibility.Collapsed : Visibility.Visible;
        UpdateBreadcrumbs(url);
        PageHost.Content = ResolvePage(path, query);
        PageScrollViewer.ChangeView(null, 0, null);
    }

    private void UpdateBreadcrumbs(string url)
    {
        var trail = BreadcrumbResolver.Resolve(url.TrimStart('/'));
        BreadcrumbsText.Text = trail.Count == 0
            ? "Home"
            : string.Join(" / ", trail.Select(segment => segment.Text));
    }

    private FrameworkElement ResolvePage(string path, Dictionary<string, string?> query)
    {
        if (path == "/login") return new LoginPage(_services);
        if (path == "/workorder/search") return new WorkOrderSearchPage(_services, query);
        if (path.StartsWith("/workorder/manage", StringComparison.Ordinal))
        {
            var id = ExtractSegment(path, "/workorder/manage/");
            query.TryGetValue("mode", out var mode);
            return new WorkOrderManagePage(_services, id, mode);
        }

        if (path.StartsWith("/workorder/print", StringComparison.Ordinal))
        {
            return new WorkOrderPrintPage(_services, ExtractSegment(path, "/workorder/print/"));
        }

        return ResolveSecondaryPage(path);
    }

    private FrameworkElement ResolveSecondaryPage(string path) => path switch
    {
        "/reports" => new ReportsPage(_services),
        "/settings" => new SettingsPage(_services),
        "/admin/buildings" => new BuildingsPage(_services),
        "/admin/teams" => new TeamsAndVendorsPage(_services),
        "/ai-agent" => new ApplicationChatPage(_services),
        _ => new HomePage(_services)
    };

    private static string? ExtractSegment(string path, string prefix) =>
        path.StartsWith(prefix, StringComparison.Ordinal) && path.Length > prefix.Length
            ? Uri.UnescapeDataString(path[prefix.Length..])
            : null;

    private void OnNavItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (!_suppressNav && args.InvokedItemContainer is NavigationViewItem { Tag: string route })
        {
            _router.NavigateTo(route);
        }
    }

    private void OnNavSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (_suppressNav || args.SelectedItem is not NavigationViewItem { Tag: string route })
        {
            return;
        }

        _router.NavigateTo(route);
    }

    private void OnToggleNavPane(object sender, RoutedEventArgs e) => NavView.IsPaneOpen = !NavView.IsPaneOpen;

    private void OnHelpClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/ai-agent");

    private void OnLoginLinkClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/login");

    private void OnBackToTopClick(object sender, RoutedEventArgs e) => PageScrollViewer.ChangeView(null, 0, null);

    private void OnDarkModeClick(object sender, RoutedEventArgs e) => _ = _theme.SetDarkModeAsync(!_theme.IsDarkMode);

    private void OnNotificationsClick(object sender, RoutedEventArgs e) =>
        _ = RefreshSlaAndNotificationsAsync(_currentUser?.UserName);

    private async void OnLogoutClick(object sender, RoutedEventArgs e)
    {
        UserMenuFlyout.Hide();
        await _userSession.SignOutAsync();
        _router.NavigateTo("/login");
    }

    private void OnGlobalSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        _router.NavigateTo(ClearMeasure.Bootcamp.UI.Shared.Components.GlobalSearchBox.WorkOrderSearchUrl(GlobalSearchInput.Text));
    }
}
