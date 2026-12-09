using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Remoting;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Presentation;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Uno.Extensions.Authentication;
using Uno.Extensions.Hosting;
using Uno.Extensions.Http;
using Uno.Extensions.Navigation;
using Uno.Extensions.Toolkit;

namespace ClearMeasure.Bootcamp.UI.Uno;

/// <summary>Application root configuring Uno.Extensions hosting, Material theme, HTTP remoting, auth and routing.</summary>
public partial class App : Application
{
    /// <summary>Main application window.</summary>
    public Window? MainWindow { get; private set; }

    /// <summary>Configured Uno.Extensions application host.</summary>
    public IHost? Host { get; private set; }

    /// <summary>Initializes XAML resources.</summary>
    public App()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        ClientDateFormatter.ApplyBrowserCulture(BrowserInterop.GetCulture());
        var builder = this.CreateBuilder(args)
            .Configure(host => ConfigureHost(host));

        MainWindow = builder.Window;
        Host = builder.Build();

        var services = Host.Services;
        var shell = new Shell(services);
        MainWindow.Content = shell;
        MainWindow.Activate();

        _ = InitializeAfterLaunchAsync(shell, services);
    }

    private static void ConfigureHost(IHostBuilder host) =>
        host
            .UseConfiguration(configure: configBuilder => configBuilder.EmbeddedSource<App>())
            .UseLogging()
            .UseSerialization()
            .UseHttp()
            .UseThemeSwitching()
            .UseAuthentication(auth => auth.AddCustom(custom =>
                custom.Login(async (_, _, _, credentials, _) =>
                {
                    if (credentials?.TryGetValue("Username", out var username) == true && !string.IsNullOrWhiteSpace(username))
                    {
                        BrowserInterop.SetStorage(UnoUserSession.StorageKey, username);
                        return new Dictionary<string, string> { ["Username"] = username };
                    }

                    return null;
                })))
            .UseNavigation(RegisterRoutes)
            .ConfigureServices(RegisterServices);

    private static void RegisterServices(HostBuilderContext context, IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ChurchCalendar>();
        services.AddSingleton<IWorkOrderNumberGenerator, WorkOrderNumberGenerator>();
        services.AddSingleton<IWorkOrderBuilder, WorkOrderBuilder>();
        services.AddSingleton<ITranslationService, TranslationService>();
        services.AddSingleton<AppRouter>();
        services.AddSingleton<UnoThemeState>();
        services.AddSingleton<WorkOrderChangeHub>();
        services.AddSingleton<WorkOrderSearchState>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<App>());
        RegisterRemoting(services);
        services.AddSingleton<UnoUserSession>();
        services.AddSingleton<IUserSession>(sp => sp.GetRequiredService<UnoUserSession>());
        services.AddSingleton<IFeatureFlags>(sp => new BusFeatureFlags(
            sp.GetRequiredService<IBus>(),
            sp.GetService<ILogger<BusFeatureFlags>>(),
            sp.GetRequiredService<IUserSession>()));
        services.AddSingleton(sp => new WorkOrderBulkActionService(
            sp.GetRequiredService<IBus>(),
            sp.GetRequiredService<WorkOrderChangeHub>().Publish));
    }

    private static void RegisterRemoting(IServiceCollection services)
    {
        services.AddSingleton<IPublisherGateway>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            Func<string?> getUser = () => BrowserInterop.GetStorage(UnoUserSession.StorageKey);
            var handler = new PublisherGatewayHeaderHandler(config, getUser)
            {
                InnerHandler = new HttpClientHandler()
            };
            var client = new HttpClient(handler) { BaseAddress = new Uri(BrowserInterop.GetOrigin()) };
            return new PublisherGateway(client, config, getUser);
        });
        services.AddSingleton<IBus>(sp => new RemotableBus(
            sp.GetRequiredService<IMediator>(),
            sp.GetRequiredService<IPublisherGateway>()));
    }

    private static void RegisterRoutes(IViewRegistry views, IRouteRegistry routes)
    {
        views.Register(
            new ViewMap(View: typeof(Shell)),
            new ViewMap(View: typeof(LoginPage), ViewModel: typeof(LoginModel)),
            new ViewMap(View: typeof(HomePage), ViewModel: typeof(HomeModel)),
            new ViewMap(View: typeof(WorkOrderSearchPage)),
            new ViewMap(View: typeof(WorkOrderManagePage)),
            new ViewMap(View: typeof(WorkOrderPrintPage)),
            new ViewMap(View: typeof(ReportsPage), ViewModel: typeof(ReportsModel)),
            new ViewMap(View: typeof(SettingsPage)),
            new ViewMap(View: typeof(BuildingsPage), ViewModel: typeof(BuildingsModel)),
            new ViewMap(View: typeof(TeamsAndVendorsPage), ViewModel: typeof(TeamsAndVendorsModel)),
            new ViewMap(View: typeof(ApplicationChatPage)));

        routes.Register(new RouteMap("", View: views.FindByView<Shell>()));
    }

    private static async Task InitializeAfterLaunchAsync(Shell shell, IServiceProvider services)
    {
        BrowserInterop.EnableAccessibility();
        try
        {
            var theme = services.GetRequiredService<UnoThemeState>();
            await theme.AttachAsync(shell, services.GetService<IThemeService>());
        }
        catch (Exception)
        {
            // Keep shell startup resilient if browser theme sync fails.
        }

        await shell.InitializeAsync();
    }
}
