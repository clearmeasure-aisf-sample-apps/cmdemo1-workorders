using ClearMeasure.Bootcamp.UI.Server;
using ModelContextProtocol.AspNetCore;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

/// <summary>
/// The embedded MCP endpoint must not keep a session in one process's memory: the app runs several replicas and swaps
/// revisions, and a client whose next request lands elsewhere would get "Session not found" (the TDD deploy of ui
/// 2.4.3302 failed its smoke test that way).
/// </summary>
[TestFixture]
public class McpTransportSettingsTests
{
    [Test]
    public void Apply_MakesTheHttpTransportStateless()
    {
        var options = new HttpServerTransportOptions();

        McpTransportSettings.Apply(options);

        options.Stateless.ShouldBeTrue();
    }
}
