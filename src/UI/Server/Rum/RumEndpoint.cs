using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using Microsoft.AspNetCore.Http;

namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Maps the <c>POST /_rum</c> real-user-monitoring beacon endpoint.</summary>
public static class RumEndpoint
{
    /// <summary>Maximum accepted request body size in bytes.</summary>
    private const int MaxBodyBytes = 4096;

    /// <summary>Maps <c>POST /_rum</c>: 404 when the <c>rum-beacon</c> flag is off, 413 for large bodies, 400 for invalid payloads.</summary>
    public static void MapRumEndpoint(this WebApplication app) =>
        app.MapPost("/_rum", HandleAsync);

    private static async Task<IResult> HandleAsync(HttpRequest request, IFeatureFlagEvaluator flags)
    {
        var enabled = await flags.IsEnabledAsync(FeatureFlagNames.RumBeacon);
        if (!enabled)
        {
            return Results.NotFound();
        }

        return await ReadAndRecordAsync(request);
    }

    private static async Task<IResult> ReadAndRecordAsync(HttpRequest request)
    {
        if (request.ContentLength is > MaxBodyBytes)
        {
            return Results.StatusCode(413);
        }

        var beacon = await ReadBodyAsync(request);
        if (beacon is null || !RumBeaconValidator.IsValid(beacon))
        {
            return Results.BadRequest();
        }

        RumMetrics.Record(beacon);
        return Results.NoContent();
    }

    private static async Task<RumBeacon?> ReadBodyAsync(HttpRequest request)
    {
        try
        {
            return await request.ReadFromJsonAsync<RumBeacon>();
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
