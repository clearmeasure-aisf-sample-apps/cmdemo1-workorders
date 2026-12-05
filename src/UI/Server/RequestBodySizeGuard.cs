using ClearMeasure.Bootcamp.UI.Server.Middleware;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Owns the request body size policy (#2073): a config-bound general cap (default 2 MiB) applied to Kestrel's
/// <see cref="KestrelServerLimits.MaxRequestBodySize"/>, a named higher cap for the CSV bulk import, a 413 for a
/// declared oversize body before anything buffers it, and the buffering limit used by
/// <see cref="RequestBodyBufferingPipeline"/> instead of <see cref="long.MaxValue"/>. Every configured value is
/// clamped so zero, negative or huge settings never disable the cap.
/// </summary>
public static class RequestBodySizeGuard
{
    /// <summary>Smallest cap a setting can produce: 1 KiB.</summary>
    internal const long MinBytes = 1024;

    /// <summary>Largest cap a setting can produce: 100 MiB.</summary>
    internal const long CeilingBytes = 100L * 1024 * 1024;

    private const string BulkImportLeaf = "work-orders/bulk-import";

    /// <summary>Binds <see cref="RequestBodySizeGuardOptions"/> from configuration, defaults when the section is absent.</summary>
    private static RequestBodySizeGuardOptions Bind(IConfiguration configuration) =>
        configuration.GetSection(RequestBodySizeGuardOptions.SectionName).Get<RequestBodySizeGuardOptions>()
        ?? new RequestBodySizeGuardOptions();

    /// <summary>Sets Kestrel's server-wide body limit to the clamped general cap.</summary>
    public static void Apply(KestrelServerLimits limits, IConfiguration configuration) =>
        limits.MaxRequestBodySize = Clamp(Bind(configuration).MaxRequestBodyBytes);

    /// <summary>Clamps a configured cap into [<see cref="MinBytes"/>, <see cref="CeilingBytes"/>].</summary>
    internal static long Clamp(long configuredBytes) => Math.Clamp(configuredBytes, MinBytes, CeilingBytes);

    /// <summary>The cap for <paramref name="path"/>: the bulk-import override on that route, the general cap elsewhere.</summary>
    internal static long MaxFor(PathString path, RequestBodySizeGuardOptions options) =>
        Clamp(IsBulkImportPath(path) ? options.BulkImportMaxRequestBodyBytes : options.MaxRequestBodyBytes);

    /// <summary>True for <c>api/work-orders/bulk-import</c>, versioned or not.</summary>
    private static bool IsBulkImportPath(PathString path) =>
        string.Equals(ApiPath.Parse(path.Value).Leaf, BulkImportLeaf, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the request declares a body longer than <paramref name="maxBytes"/>.</summary>
    internal static bool IsOversize(HttpRequest request, long maxBytes) => request.ContentLength > maxBytes;

    /// <summary>
    /// Sets the per-request body limit for the path, answers 413 when the declared length is already over it, and
    /// otherwise calls <paramref name="next"/>. A chunked body that grows past the limit fails in the server on read.
    /// </summary>
    internal static async Task InvokeAsync(HttpContext context, RequestDelegate next, RequestBodySizeGuardOptions options)
    {
        var maxBytes = MaxFor(context.Request.Path, options);
        SetRequestLimit(context, maxBytes);
        if (IsOversize(context.Request, maxBytes))
        {
            await ProblemDetailsWriter.WriteAsync(context, StatusCodes.Status413PayloadTooLarge, "Payload Too Large",
                $"Request body exceeds {maxBytes} bytes.");
            return;
        }

        await next(context);
    }

    private static void SetRequestLimit(HttpContext context, long maxBytes)
    {
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
        {
            feature.MaxRequestBodySize = maxBytes;
        }
    }
}

/// <summary>Runs <see cref="RequestBodySizeGuard"/> ahead of request body buffering.</summary>
internal sealed class RequestBodySizeMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context, IOptions<RequestBodySizeGuardOptions> options) =>
        RequestBodySizeGuard.InvokeAsync(context, next, options.Value);
}
