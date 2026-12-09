namespace ClearMeasure.Bootcamp.UI.Shared.Remoting;

/// <summary>
/// How long the client waits after the server answers 429. The server's <c>Retry-After</c> is the whole length of its sliding
/// window, but the window frees capacity a segment at a time, so the client waits that long only up to <see cref="Longest"/>
/// and tries again, and waits <see cref="Shortest"/> when the answer names no time.
/// </summary>
public static class RateLimitWait
{
    public static readonly TimeSpan Shortest = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(15);

    public static TimeSpan For(HttpResponseMessage refused)
    {
        var asked = refused.Headers.RetryAfter?.Delta ?? Shortest;
        return TimeSpan.FromTicks(Math.Clamp(asked.Ticks, Shortest.Ticks, Longest.Ticks));
    }
}
