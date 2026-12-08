using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// The embedded MCP endpoint must not keep a session in one process's memory: the app runs several replicas and swaps
/// revisions, and a client whose next request lands elsewhere would get "Session not found" (the TDD deploys of ui
/// 2.4.3302 failed its smoke test that way).
/// </summary>
[TestFixture]
public class EmbeddedMcpServerTransportTests
{
    [Test]
    public void AddEmbeddedMcpServer_ConfiguresStatelessHttpTransport()
    {
        var services = new ServiceCollection();

        ServerServices.AddEmbeddedMcpServer(services);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<HttpServerTransportOptions>>().Value.Stateless.ShouldBeTrue();
    }
}
