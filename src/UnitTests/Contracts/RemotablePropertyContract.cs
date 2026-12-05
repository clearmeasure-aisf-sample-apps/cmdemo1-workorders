namespace ClearMeasure.Bootcamp.UnitTests.Contracts;

/// <summary>
/// A single public serialized property and the JSON-relevant type name of its value.
/// </summary>
/// <param name="Name">Property name as declared on the type.</param>
/// <param name="TypeName">Value type name plus assembly, resolvable via <see cref="Type.GetType(string)"/>.</param>
public sealed record RemotablePropertyContract(string Name, string TypeName);
