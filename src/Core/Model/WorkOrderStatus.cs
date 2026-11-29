// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): AutoBogus test-data materialization / System.Text.Json set-by-convention requires mutable setters

using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ClearMeasure.Bootcamp.Core.Model;

[JsonConverter(typeof(WorkOrderStatusJsonConverter))]
public class WorkOrderStatus : IEquatable<WorkOrderStatus>
{

    public static readonly WorkOrderStatus None = new("", "", "", 0);
    public static readonly WorkOrderStatus Draft = new("DRT", "Draft", "Draft", 1);
    public static readonly WorkOrderStatus Assigned = new("ASD", "Assigned", "Assigned", 2);
    public static readonly WorkOrderStatus InProgress = new("IPG", "InProgress", "In Progress", 3);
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

    /// <summary>
    /// Exists for test-data materialization (AutoBogus). Yields a
    /// transient None-equivalent (<c>Code == ""</c>); not a canonical instance.
    /// </summary>
    public WorkOrderStatus()
    {
        Code = "";
        Key = "";
        FriendlyName = "";
    }

    internal WorkOrderStatus(string code, string key, string friendlyName, byte sortBy)
    {
        Code = code;
        Key = key;
        FriendlyName = friendlyName;
        SortBy = sortBy;
    }

    public static IReadOnlyList<WorkOrderStatus> GetAllItems()
    {
        return AllStatuses;
    }

    public string Code { get; }

    public string Key { get; }

    public string FriendlyName { get; set; }

    public byte SortBy { get; set; }

    /// <inheritdoc />
    public bool Equals(WorkOrderStatus? other) =>
        ReferenceEquals(this, other) || HasSameCode(other);

    private bool HasSameCode(WorkOrderStatus? other) =>
        other is not null
        && GetType() == other.GetType()
        && CodesEqual(other.Code);

    private bool CodesEqual(string? otherCode) =>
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
    /// True when this is the explicit empty state (<see cref="None"/> or a transient
    /// <c>Code == ""</c> materialization); false for any populated status.
    /// </summary>
    public bool IsEmpty => Code == "";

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
    /// Resolves a status by its <see cref="Key"/> (ordinal, case-insensitive match).
    /// An empty string resolves to <see cref="None"/>.
    /// </summary>
    public static WorkOrderStatus FromKey(string? key)
    {
        return Resolve(key, nameof(key), static value => value, KeyLookup);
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
