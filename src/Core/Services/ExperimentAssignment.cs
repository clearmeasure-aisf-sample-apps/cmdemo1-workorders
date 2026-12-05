using System.Security.Cryptography;
using System.Text;

namespace ClearMeasure.Bootcamp.Core.Services;

/// <summary>
/// Deterministic A/B bucketing for user-level experiments. The same experiment key and user name
/// always resolve to the same variant, across processes and restarts.
/// </summary>
public static class ExperimentAssignment
{
    /// <summary>Control variant identifier.</summary>
    public const string VariantA = "A";

    /// <summary>Experiment variant identifier.</summary>
    public const string VariantB = "B";

    /// <summary>
    /// Buckets <paramref name="userName"/> into <see cref="VariantA"/> or <see cref="VariantB"/> for
    /// <paramref name="experimentKey"/>. Uses a stable SHA-256 hash of "key:user" (never
    /// <c>string.GetHashCode</c>, which is randomized per process): first hash byte even → A, odd → B.
    /// </summary>
    public static string Variant(string experimentKey, string userName) =>
        (SHA256.HashData(Encoding.UTF8.GetBytes($"{experimentKey}:{userName}"))[0] & 1) == 0
            ? VariantA
            : VariantB;
}
