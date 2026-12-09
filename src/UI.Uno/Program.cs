using Uno.UI;
using Uno.UI.Hosting;

namespace ClearMeasure.Bootcamp.UI.Uno;

/// <summary>WebAssembly entry point for the Uno Platform Work Orders client.</summary>
public static class Program
{
    /// <summary>Configures accessibility semantics and starts the Skia WebAssembly host.</summary>
    public static async Task Main(string[] args)
    {
        FeatureConfiguration.AutomationPeer.AutoEnableAccessibility = true;

        var host = UnoPlatformHostBuilder.Create()
            .App(() => new App())
            .UseWebAssembly()
            .Build();

        await host.RunAsync();
    }
}
