using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core.FeatureFlags;

namespace ClearMeasure.Bootcamp.UI.Server.Rum;

/// <summary>Maps the <c>POST /_rum</c> real-user-monitoring beacon endpoint.</summary>
public static class RumEndpoint
{
    /// <summary>Maximum accepted request body size in bytes.</summary>
    private const int MaxBodyBytes = 4096;

    /// <summary>Maps <c>POST /_rum</c>: 404 when the <c>rum-beacon</c> flag is off, 413 for large bodies, 400 for invalid payloads.</summary>
    public static void MapRumEndpoint(this WebApplication app) =>
        app.MapPost("/_rum", HandleAsync);

    /// <summary>Returns 404 when the <c>rum-beacon</c> flag is off, otherwise records the beacon.</summary>
    private static async Task<IResult> HandleAsync(HttpRequest request, IFeatureFlagEvaluator flags) =>
        await flags.IsEnabledAsync(FeatureFlagNames.RumBeacon) ? await ReadAndRecordAsync(request) : Results.NotFound();

    /// <summary>Returns 413 for oversized bodies, otherwise reads and records the beacon.</summary>
    private static async Task<IResult> ReadAndRecordAsync(HttpRequest request) =>
        TooLarge(request) ? Results.StatusCode(413) : Record(await ReadBodyAsync(request));

    /// <summary>True when the declared body length exceeds <see cref="MaxBodyBytes"/>.</summary>
    private static bool TooLarge(HttpRequest request) =>
        request.ContentLength > MaxBodyBytes;

    /// <summary>Applies a valid beacon to the metrics, or returns 400 for an invalid one.</summary>
    private static IResult Record(RumBeacon? beacon) =>
        IsAcceptable(beacon) ? Apply(beacon) : Results.BadRequest();

    /// <summary>Records a beacon into <see cref="RumMetrics"/> and returns 204.</summary>
    private static IResult Apply([NotNullWhen(true)] RumBeacon beacon)
    {
        RumMetrics.Record(beacon);
        return Results.NoContent();
    }

    /// <summary>True when <paramref name="beacon"/> is present and passes <see cref="RumBeaconValidator"/>.</summary>
    private static bool IsAcceptable([NotNullWhen(true)] RumBeacon? beacon) =>
        beacon is not null && RumBeaconValidator.IsValid(beacon);

    /// <summary>Reads the JSON body, returning null when the body is not a parseable beacon.</summary>
    private static async Task<RumBeacon?> ReadBodyAsync(HttpRequest request)
    {
        try
        {
            return await request.ReadFromJsonAsync<RumBeacon>();
        }
        catch (Exception ex) when (IsBadBody(ex))
        {
            return null;
        }
    }

    /// <summary>True when <paramref name="ex"/> marks the body as unparseable.</summary>
    private static bool IsBadBody(Exception ex) =>
        ex is JsonException or InvalidOperationException;
}
