namespace ClearMeasure.Bootcamp.UnitTests.Contracts;

/// <summary>
/// One published remotable message type and the wire-contract properties other clients depend on.
/// </summary>
/// <param name="TypeName">Full type name plus assembly, exactly as <c>WebServiceMessage</c> builds it.</param>
/// <param name="Properties">Wire-contract properties (public setter or init accessor), sorted by name.</param>
/// <param name="IsRequest">Whether the type implements <c>IRemotableRequest</c>, recorded so discovery never resolves the type.</param>
/// <param name="IsEvent">Whether the type implements <c>IRemotableEvent</c>, recorded so discovery never resolves the type.</param>
public sealed record RemotableTypeContract(
    string TypeName,
    IReadOnlyList<RemotablePropertyContract> Properties,
    bool IsRequest,
    bool IsEvent);
