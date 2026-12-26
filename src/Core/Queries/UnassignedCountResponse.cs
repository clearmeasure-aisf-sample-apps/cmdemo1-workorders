namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// The live count of work orders awaiting assignment. A dedicated response type keeps the value
/// a remotable, JSON-serialisable object: primitive return types do not survive the Blazor WASM
/// single-API round trip, because the client resolves the response type by name.
/// </summary>
public record UnassignedCountResponse(int Count);