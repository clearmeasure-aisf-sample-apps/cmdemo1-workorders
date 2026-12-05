namespace ClearMeasure.Bootcamp.UI.Server.Chaos;

/// <summary>
/// Per-request (scoped) chaos fault state. The <see cref="ChaosFaultInjectionMiddleware"/> arms the fault when the
/// <c>X-Chaos-Fault</c> header is present and the <c>chaos-fault-injection</c> flag is on; the
/// <see cref="ChaosFaultBehavior{TRequest, TResponse}"/> reads it before the next MediatR handler runs.
/// Registered as scoped in <c>UIServiceRegistry</c>.
/// </summary>
public sealed class ChaosFaultState
{
    /// <summary>The armed fault kind: <c>latency</c>, <c>error</c>, or <c>db</c>. <c>null</c> when no fault is armed.</summary>
    public string? Fault { get; set; }

    /// <summary>Delay in milliseconds for a <c>latency</c> fault; ignored for other kinds.</summary>
    public int LatencyMilliseconds { get; set; }
}
