using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Work-order status identity with distinct roles per member (the canonical static instances are immutable):
/// <see cref="Code"/> is the database identity (SQL Server <c>nchar(3)</c>),
/// <see cref="Key"/> is the JSON identity, <see cref="FriendlyName"/> is the human display text,
/// <see cref="SortBy"/> is the presentation order, and <see cref="None"/> is the explicit empty state.
/// </summary>
[JsonConverter(typeof(WorkOrderStatusJsonConverter))]
public class WorkOrderStatus : IEquatable<WorkOrderStatus>
{

    public static readonly WorkOrderStatus None = new("", "", "", 0);
    public static readonly WorkOrderStatus Draft = new("DRT", "Draft", "Draft", 1);
    public static readonly WorkOrderStatus Assigned = new("ASD", "Assigned", "Assigned", 2);
    public static readonly WorkOrderStatus InProgress = new("IPG", "InProgress", "In Progress", 3);

    /// <summary>
    /// Open work-order statuses: Draft, Assigned and InProgress.
    /// </summary>
    public static readonly IReadOnlyList<WorkOrderStatus> OpenStatuses = [Draft, Assigned, InProgress];

    public static readonly WorkOrderStatus Complete = new("CMP", "Complete", "Complete", 4);
    public static readonly WorkOrderStatus Cancelled = new("CNL", "Cancelled", "Cancelled", 5);

    /// <summary>
    /// Internal identity for the canonical statuses; each member maps to the three-letter
    /// <see cref="Code"/> string stored on the matching <see cref="WorkOrderStatus"/> instance.
    /// </summary>
    internal enum WorkOrderStatusCode
    {
        None = 0,
        Draft,
        Assigned,
        InProgress,
        Complete,
        Cancelled
    }

    /// <summary>
    /// Intentionally excludes <see cref="None"/> (the single explicit empty state); it is resolved
    /// directly from the empty string by <see cref="FromCode"/> and <see cref="FromKey"/>, not via lookup.
    /// </summary>
    private static readonly WorkOrderStatus[] AllStatuses = [Draft, Assigned, InProgress, Complete, Cancelled];

    /// <summary>
    /// Maps every <see cref="WorkOrderStatusCode"/> member to its canonical <see cref="WorkOrderStatus"/>
    /// (a table rather than a switch keeps the mapping branch-free).
    /// </summary>
    private static readonly ImmutableDictionary<WorkOrderStatusCode, WorkOrderStatus> StatusByCode =
        new Dictionary<WorkOrderStatusCode, WorkOrderStatus>
        {
            [WorkOrderStatusCode.None] = None,
            [WorkOrderStatusCode.Draft] = Draft,
            [WorkOrderStatusCode.Assigned] = Assigned,
            [WorkOrderStatusCode.InProgress] = InProgress,
            [WorkOrderStatusCode.Complete] = Complete,
            [WorkOrderStatusCode.Cancelled] = Cancelled
        }.ToImmutableDictionary();

    private static WorkOrderStatus GetStatus(WorkOrderStatusCode code) => StatusByCode[code];

    private static string GetCode(WorkOrderStatusCode code) =>
        GetStatus(code).Code;

    /// <summary>
    /// Backed by <see cref="WorkOrderStatusCode"/>: every non-<see cref="WorkOrderStatusCode.None"/>
    /// member contributes its mapped three-letter code as a lookup key.
    /// </summary>
    private static readonly ImmutableDictionary<string, WorkOrderStatus> CodeLookup =
        Enum.GetValues<WorkOrderStatusCode>()
            .Where(instance => instance != WorkOrderStatusCode.None)
            .ToImmutableDictionary(GetCode, GetStatus, StringComparer.Ordinal);

    // SQL Server nchar(3) columns surface trailing-pad spaces; trimming keeps lookups stable.
    private static string NormalizeCode(string code) => code.Trim();

    private static readonly ImmutableDictionary<string, WorkOrderStatus> KeyLookup =
        AllStatuses.ToImmutableDictionary(instance => instance.Key, StringComparer.OrdinalIgnoreCase);

    internal WorkOrderStatus(string code, string key, string friendlyName, byte sortBy)
    {
        Code = code;
        Key = key;
        FriendlyName = friendlyName;
        SortBy = sortBy;
    }

    /// <summary>
    /// All populated statuses in <see cref="SortBy"/> order. Intentionally excludes
    /// <see cref="None"/> (the single explicit empty state); it is resolved directly from the
    /// empty string by <see cref="FromCode"/> and <see cref="FromKey"/>, not via lookup.
    /// </summary>
    public static IReadOnlyList<WorkOrderStatus> GetAllItems()
    {
        return AllStatuses;
    }

    /// <summary>
    /// Database/ORM identity (SQL Server <c>nchar(3)</c>). Trailing pad spaces from the column
    /// are trimmed on lookup by <see cref="FromCode"/>; never used as the JSON wire identity.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// JSON wire identity. Serialized/deserialized by <see cref="WorkOrderStatusJsonConverter"/>
    /// and resolved via <see cref="FromKey"/> (case-insensitive).
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Display-only text. Never used for identity, lookup, or the wire format;
    /// use <see cref="Display"/> for presentation.
    /// </summary>
    public string FriendlyName { get; }

    /// <summary>
    /// Stable presentation ordering; higher values sort later.
    /// </summary>
    public byte SortBy { get; }

    /// <summary>
    /// The single display entry point for user-facing text (delegates to <see cref="FriendlyName"/>).
    /// </summary>
    public string Display => FriendlyName;

    /// <inheritdoc />
    public bool Equals(WorkOrderStatus? other) =>
        ReferenceEquals(this, other) || HasSameCode(other);

    private bool HasSameCode(WorkOrderStatus? other) =>
        other is not null
        && GetType() == other.GetType()
        && CodesEqual(other.Code);

    private bool CodesEqual(string otherCode) =>
        string.Equals(Code, otherCode, StringComparison.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as WorkOrderStatus);

    public override string ToString()
    {
        return FriendlyName;
    }

    public override int GetHashCode()
    {
        return Code.GetHashCode();
    }

    /// <summary>
    /// Value equality by <see cref="Code"/> (not reference). Thin wrapper over
    /// <see cref="Equals(WorkOrderStatus?)"/> so Qodana reference-comparison findings
    /// and CRAP stay on the covered Equals path.
    /// </summary>
    public static bool operator ==(WorkOrderStatus? left, WorkOrderStatus? right) =>
        left?.Equals(right) ?? right is null;

    public static bool operator !=(WorkOrderStatus? left, WorkOrderStatus? right) =>
        !(left == right);

    /// <summary>
    /// True when this is the explicit empty state (<see cref="None"/>), the only status reachable
    /// with <c>Code == ""</c> (via <see cref="None"/> directly, or <see cref="FromCode"/> /
    /// <see cref="FromKey"/> resolving an empty string); false for any populated status.
    /// </summary>
    public bool IsEmpty => Code == "";

    /// <summary>
    /// True when this status is one of the open statuses (<see cref="Draft"/>, <see cref="Assigned"/>,
    /// <see cref="InProgress"/>); see <see cref="OpenStatuses"/>.
    /// </summary>
    public bool IsOpen => OpenStatuses.Contains(this);

    /// <summary>
    /// Resolves a status by its trimmed <see cref="Code"/> (exact ordinal match).
    /// SQL Server nchar(3) can surface trailing pads; the input is trimmed first.
    /// A normalized empty string resolves to <see cref="None"/>.
    /// </summary>
    public static WorkOrderStatus FromCode(string? code)
    {
        return Resolve(code, nameof(code), NormalizeCode, CodeLookup);
    }

    /// <summary>
    /// Resolves a status by its <see cref="Key"/> (trimmed, case-insensitive match).
    /// The input is trimmed first; a normalized empty string resolves to <see cref="None"/>.
    /// </summary>
    public static WorkOrderStatus FromKey(string? key)
    {
        return Resolve(key, nameof(key), NormalizeCode, KeyLookup);
    }

    /// <summary>
    /// Shared resolve-or-throw skeleton for <see cref="FromCode"/> and <see cref="FromKey"/>:
    /// null guard, empty check (resolves <see cref="None"/>), dictionary lookup, and
    /// <see cref="ArgumentOutOfRangeException"/> on miss.
    /// </summary>
    private static WorkOrderStatus Resolve(
        string? value,
        string parameterName,
        Func<string, string> normalize,
        ImmutableDictionary<string, WorkOrderStatus> lookup)
    {
        if (value is null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var normalized = normalize(value);

        if (normalized.Length == 0)
        {
            return None;
        }

        return lookup.TryGetValue(normalized, out var match)
            ? match
            : throw new ArgumentOutOfRangeException(
                parameterName,
                $"{parameterName.ToUpperInvariant()} '{value}' is not a valid {parameterName} for {nameof(WorkOrderStatus)}");
    }

}
