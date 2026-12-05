using ClearMeasure.Bootcamp.UI.Server.RateLimiting;
using Microsoft.AspNetCore.Http;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.RateLimiting;

[TestFixture]
public class PathBasedRateLimitGateTests
{
    [TestCase("/api/blazor-wasm-single-api", true)]
    [TestCase("/api/v1.0/blazor-wasm-single-api", true)]
    [TestCase("/mcp", true)]
    [TestCase("/MCP", true)]
    [TestCase("/mcp/sse", true)]
    [TestCase("/api/work-orders", true)]
    [TestCase("/api/health", true)]
    [TestCase("/", false)]
    [TestCase("/index.html", false)]
    [TestCase("/_framework/blazor.webassembly.js", false)]
    [TestCase("/work-orders/search", false)]
    [TestCase("/mcpx", false)]
    [TestCase("/_healthcheck", false)]
    public void IsLimitedPath_ReturnsExpected_When_PathGiven(string path, bool expected)
    {
        PathBasedRateLimitGate.IsLimitedPath(new PathString(path)).ShouldBe(expected, path);
    }

    [Test]
    public void AppliesTo_ReturnsTrue_When_NoEndpointMetadataButPathMatches()
    {
        var context = new DefaultHttpContext { Request = { Path = "/api/blazor-wasm-single-api" } };

        context.GetEndpoint().ShouldBeNull();
        PathBasedRateLimitGate.AppliesTo(context).ShouldBeTrue();
    }

    [TestCase("/mcp", true)]
    [TestCase("/mcp/messages", true)]
    [TestCase("/api/mcp", false)]
    [TestCase("", false)]
    public void IsMcpPath_ReturnsExpected_When_PathGiven(string path, bool expected)
    {
        PathBasedRateLimitGate.IsMcpPath(new PathString(path)).ShouldBe(expected, path);
    }
}
