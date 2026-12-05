namespace ClearMeasure.Bootcamp.Benchmarks;

/// <summary>
/// A read-only clock pinned to a single instant, so benchmarks are deterministic.
/// </summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    /// <summary>
    /// Creates the fixed clock pinned to <paramref name="utcNow"/>.
    /// </summary>
    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    /// <summary>
    /// The instant this clock is pinned to.
    /// </summary>
    public override DateTimeOffset GetUtcNow() => _utcNow;
}
