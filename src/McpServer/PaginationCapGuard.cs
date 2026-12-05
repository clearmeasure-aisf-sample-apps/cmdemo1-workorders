using ClearMeasure.Bootcamp.Core.Queries;

namespace ClearMeasure.Bootcamp.McpServer;

/// <summary>
/// Enforces a maximum page size on list queries served to MCP clients (#2076), so one anonymous list call cannot
/// turn into a full-table read and serialization spike. The cap (default 100) is clamped to
/// [1, <see cref="CeilingPageSize"/>]; a requested page size above the cap is clamped down and an omitted one gets the cap.
/// </summary>
public sealed class PaginationCapGuard
{
    /// <summary>Default most items per list call.</summary>
    public const int DefaultMaxPageSize = 100;

    /// <summary>Largest cap a guard can be built with.</summary>
    public const int CeilingPageSize = 1000;

    /// <summary>Builds the guard with <paramref name="maxPageSize"/> clamped to [1, <see cref="CeilingPageSize"/>].</summary>
    public PaginationCapGuard(int maxPageSize) => MaxPageSize = Math.Clamp(maxPageSize, 1, CeilingPageSize);

    /// <summary>The guard with the default cap, used by the MCP list tools.</summary>
    public static PaginationCapGuard Default { get; } = new(DefaultMaxPageSize);

    /// <summary>The clamped cap in force.</summary>
    public int MaxPageSize { get; }

    /// <summary>The page size to use: the cap when <paramref name="requested"/> is omitted, otherwise the request clamped to [1, cap].</summary>
    public int PageSize(int? requested) => requested is { } size ? Math.Clamp(size, 1, MaxPageSize) : MaxPageSize;

    /// <summary>Limits <paramref name="query"/> to one page at the database and returns it.</summary>
    public WorkOrderSpecificationQuery Limit(WorkOrderSpecificationQuery query)
    {
        query.Take = PageSize(query.Take);
        return query;
    }

    /// <summary>At most <see cref="MaxPageSize"/> of <paramref name="items"/>, in order.</summary>
    public T[] Cap<T>(IEnumerable<T> items) => items.Take(MaxPageSize).ToArray();
}
