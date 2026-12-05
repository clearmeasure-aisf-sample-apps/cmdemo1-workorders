namespace ClearMeasure.Bootcamp.UI.Server.Chaos;

/// <summary>
/// Thrown by the chaos fault-injection pipeline (middleware or <see cref="ChaosFaultBehavior{TRequest, TResponse}"/>)
/// when an <c>X-Chaos-Fault: error</c> or <c>X-Chaos-Fault: db</c> header is present and the
/// <c>chaos-fault-injection</c> feature flag is enabled. It exercises the real error-handling path without
/// leaking implementation detail to the client.
/// </summary>
public sealed class ChaosInjectedException : Exception
{
    /// <summary>Creates an exception for a fault kind (<c>error</c> or <c>db</c>).</summary>
    public ChaosInjectedException(string faultKind)
        : base($"Chaos fault injected: {faultKind}")
    {
    }
}
