using ModelContextProtocol.AspNetCore;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// How the embedded MCP endpoint carries a conversation. It is stateless: every request carries all it needs, so any
/// replica or revision of the app can answer it. A stateful session lives in one process's memory, and a client whose
/// next request reaches another replica (the app scales out under load) or a new revision (an update swaps them) gets
/// "Session not found". The tools and resources never call back into the client, so nothing is lost.
/// </summary>
public static class McpTransportSettings
{
    public static void Apply(HttpServerTransportOptions options) => options.Stateless = true;
}
