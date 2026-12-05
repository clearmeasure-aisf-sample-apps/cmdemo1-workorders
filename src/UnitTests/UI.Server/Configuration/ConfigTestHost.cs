using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Configuration;

/// <summary>
/// Builds a bare host from an in-memory configuration plus a registration action and returns the
/// startup exception (or null) so config tests can assert an invalid value fails at startup.
/// </summary>
internal static class ConfigTestHost
{
    /// <summary>Starts a host with the given in-memory config and registration; returns the startup exception or null.</summary>
    internal static async Task<Exception?> StartAsync(
        IReadOnlyDictionary<string, string?> values, Action<IConfiguration, IServiceCollection> register)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<IConfiguration>(configuration);
                register(configuration, services);
            })
            .Build();
        try
        {
            await host.StartAsync();
            return null;
        }
        catch (OptionsValidationException ex)
        {
            return ex;
        }
        finally
        {
            await host.StopAsync();
        }
    }
}
