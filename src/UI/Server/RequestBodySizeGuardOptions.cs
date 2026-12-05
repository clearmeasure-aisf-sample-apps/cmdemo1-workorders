namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Configuration for <see cref="RequestBodySizeGuard"/>: the largest request body accepted in general and the named
/// higher override for the CSV bulk import.
/// </summary>
public sealed class RequestBodySizeGuardOptions
{
    /// <summary>Configuration section bound to these options.</summary>
    public const string SectionName = "RequestBodySizeGuard";

    /// <summary>Default general cap: 2 MiB.</summary>
    public const long DefaultMaxRequestBodyBytes = 2L * 1024 * 1024;

    /// <summary>Default bulk-import cap: 10 MiB, the size the CSV import has always accepted.</summary>
    public const long DefaultBulkImportMaxRequestBodyBytes = 10L * 1024 * 1024;

    /// <summary>Most bytes any request body may carry, unless a named override below applies.</summary>
    public long MaxRequestBodyBytes { get; init; } = DefaultMaxRequestBodyBytes;

    /// <summary>Most bytes a <c>work-orders/bulk-import</c> upload may carry.</summary>
    public long BulkImportMaxRequestBodyBytes { get; init; } = DefaultBulkImportMaxRequestBodyBytes;
}
