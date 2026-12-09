using System.Reflection;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Sign-in page backed by <see cref="LoginModel"/>.</summary>
public sealed partial class LoginPage : UserControl
{
    private readonly LoginModel _model;
    private readonly AppRouter _router;
    private readonly List<LoginEmployeeOption> _options = [];

    /// <summary>Creates the sign-in page and loads employee options.</summary>
    public LoginPage(IServiceProvider services)
    {
        InitializeComponent();
        _model = new LoginModel(services.GetRequiredService<IBus>(), services.GetRequiredService<IUserSession>());
        _router = services.GetRequiredService<AppRouter>();
        BrowserInterop.SetTitle("Login - .NET Conf Work Orders");
        SetFooterMeta(services);
        _ = LoadEmployeesAsync();
    }

    private void SetFooterMeta(IServiceProvider services)
    {
        var clock = services.GetRequiredService<TimeProvider>();
        var env = services.GetService<IHostEnvironment>()?.EnvironmentName ?? "Production";
        var version = Assembly.GetEntryAssembly()
            ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";
        FooterMetaText.Text = $"Kalahari Church · {clock.GetLocalNow().Year} · Version {version} · {env}";
    }

    private async Task LoadEmployeesAsync()
    {
        try
        {
            var items = await _model.Employees;
            _options.Clear();
            _options.AddRange(items);
            UserCombo.ItemsSource = _options;
        }
        catch (Exception ex)
        {
            ShowError("Error loading employees: " + ex.Message);
        }
    }

    private void OnUserSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = UserCombo.SelectedItem as LoginEmployeeOption;
        LoginButton.IsEnabled = selected is not null;
        WelcomeBackText.Text = selected is null ? "" : $"Welcome back, {selected.FullName}!";
        WelcomeBackText.Visibility = selected is null ? Visibility.Collapsed : Visibility.Visible;
        ErrorText.Visibility = Visibility.Collapsed;
    }

    private async void OnLoginClick(object sender, RoutedEventArgs e)
    {
        var selected = UserCombo.SelectedItem as LoginEmployeeOption;
        await SignInAsync(selected?.UserName);
    }

    private async void OnLovejoyClick(object sender, RoutedEventArgs e) =>
        await SignInAsync(LoginModel.TimothyLovejoyUsername);

    private async Task SignInAsync(string? username)
    {
        var error = await _model.SignInAsync(username, _options);
        if (error is not null)
        {
            ShowError(error);
            return;
        }

        _router.NavigateTo("/");
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
