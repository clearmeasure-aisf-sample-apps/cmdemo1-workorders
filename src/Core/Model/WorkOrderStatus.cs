// ReSharper disable PropertyCanBeMadeInitOnly.Global -- Qodana P5 (#9440): AutoBogus test-data materialization / System.Text.Json set-by-convention requires mutable setters

using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ClearMeasure.Bootcamp.Core.Model;

/// <summary>
/// Immutable work-order status identity with distinct roles per member:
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
    public static readonly WorkOrderStatus Complete = new("CMP", "Complete", "Complete", 4);
    public static readonly WorkOrderStatus Cancelled = new("CNL", "Cancelled", "Cancelled", 5);

    private static readonly WorkOrderStatus[] AllStatuses = [Draft, Assigned, InProgress, Complete, Cancelled];

    private static readonly ImmutableDictionary<string, WorkOrderStatus> CodeLookup =
        AllStatuses.ToImmutableDictionary(instance => NormalizeCode(instance.Code), StringComparer.Ordinal);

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
    public string FriendlyName { get; set; }

    /// <summary>
    /// Stable presentation ordering; higher values sort later.
    /// </summary>
    public byte SortBy { get; set; }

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
        ArgumentNullException.ThrowIfNull(code, nameof(code));

        var normalized = NormalizeCode(code);

        return Resolve(normalized, CodeLookup, nameof(code), code);
    }

    /// <summary>
    /// Resolves a status by its <see cref="Key"/> (ordinal, case-insensitive match).
    /// An empty string resolves to <see cref="None"/>.
    /// </summary>
    public static WorkOrderStatus FromKey(string? key)
    {
        ArgumentNullException.ThrowIfNull(key, nameof(key));

        return Resolve(key, KeyLookup, nameof(key), key);
    }

    private static WorkOrderStatus Resolve(
        string value,
        IReadOnlyDictionary<string, WorkOrderStatus> lookup,
        string paramName,
        string original)
    {
        if (value.Length == 0)
        {
            return None;
        }

        var label = paramName.Length > 0 ? char.ToUpperInvariant(paramName[0]) + paramName[1..] : paramName;
        return lookup.TryGetValue(value, out var match)
            ? match
            : throw new ArgumentOutOfRangeException(
                paramName,
                $"{label} '{original}' is not a valid {paramName} for {nameof(WorkOrderStatus)}");
    }

}