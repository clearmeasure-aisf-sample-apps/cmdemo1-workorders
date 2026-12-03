namespace ClearMeasure.Bootcamp.UnitTests.Fuzz;

/// <summary>
/// Seed corpora for the fuzz targets: realistic inputs taken from the existing tests and docs
/// (bulk-import CSV header, API paths, build-facts JSON) that the mutational fuzzer mutates.
/// </summary>
public static class FuzzCorpus
{
    /// <summary>Seed CSV texts for <c>WorkOrderBulkImportCsvParser</c>.</summary>
    public static readonly string[] Csv =
    [
        "Title,Description,CreatorUsername,RoomNumber,Building,Priority,DueDate\nFix door,Door is broken,alice,101,Main Building,High,2025-01-15",
        "Title,Description,CreatorUsername\nReplace light,Light is out,bob",
        "\"Title with, comma\",\"Description with \"\"quotes\"\"\",carol",
        "Title,Description,CreatorUsername,RoomNumber,Building,Priority,DueDate\n",
        "",
        "Title,Description,CreatorUsername",
        "a,b,c\n1,2,3",
        "Title,Description,CreatorUsername\n\"multi\nline field\",desc,user"
    ];

    /// <summary>Seed request path values for <c>ApiPath.Parse</c>.</summary>
    public static readonly string[] ApiPaths =
    [
        "/api/v1.0/ping",
        "/api/v1.0/health",
        "/api/v1.0/work-orders",
        "/api/v1.0/tools/work-order-statuses",
        "/api/v1.0/work-orders/status-counts",
        "/api",
        "/",
        "",
        "not-a-path",
        "/api/v2.0/unknown",
        "/api/v1.0/"
    ];

    /// <summary>Seed JSON texts for <c>BuildFactsDocument.Parse</c>.</summary>
    public static readonly string[] BuildFacts =
    [
        "{\"version\":\"1.0.0\",\"commit\":\"abc123\",\"builtAt\":\"2025-01-01T00:00:00Z\"}",
        "{\"version\":\"2.0.0+deadbeef\"}",
        "{}",
        "[]",
        "\"just a string\"",
        "42",
        "null",
        "true",
        "{invalid json",
        "",
        "{\"a\":{\"b\":[1,2,3]}}"
    ];
}
