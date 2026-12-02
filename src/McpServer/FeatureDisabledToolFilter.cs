using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ClearMeasure.Bootcamp.McpServer;

/// <summary>
/// MCP call-tool filter that enforces <see cref="FeatureFlagNames.McpServer"/> and turns
/// <see cref="FeatureDisabledException"/> from the bus into a tool error whose text names the disabled feature.
/// </summary>
public static class FeatureDisabledToolFilter
{
    /// <summary>Wraps <paramref name="next"/>; register with <c>AddCallToolFilter</c>.</summary>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Create(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (request, cancellationToken) =>
            await IsMcpServerEnabledAsync(request, cancellationToken)
                ? await InvokeToolAsync(next, request, cancellationToken)
                : DisabledResult($"The {FeatureFlagNames.McpServer} feature is disabled, so this MCP tool cannot run.");

    private static async Task<CallToolResult> InvokeToolAsync(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next,
        RequestContext<CallToolRequestParams> request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await next(request, cancellationToken);
        }
        catch (FeatureDisabledException ex)
        {
            return DisabledResult(ex.Message);
        }
    }

    private static async Task<bool> IsMcpServerEnabledAsync(
        RequestContext<CallToolRequestParams>? request,
        CancellationToken cancellationToken)
    {
        var evaluator = request?.Services?.GetService<IFeatureFlagEvaluator>();
        return evaluator is null || await evaluator.IsEnabledAsync(FeatureFlagNames.McpServer, cancellationToken);
    }

    private static CallToolResult DisabledResult(string message) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = message }]
    };
}
