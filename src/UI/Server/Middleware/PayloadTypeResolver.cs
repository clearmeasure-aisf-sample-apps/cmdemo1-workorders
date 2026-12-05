using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;

namespace ClearMeasure.Bootcamp.UI.Server.Middleware;

/// <summary>
/// Resolves the <see cref="Type"/> a <see cref="WebServiceMessage.TypeName"/> names, without instantiating it,
/// and answers whether that type is on the HTTP allow-list. Resolution is done with
/// <see cref="Type.GetType(string, bool)"/> and <c>throwOnError: false</c> so an unknown name returns null instead of
/// loading and running a type; only types assignable to <see cref="IRemotableRequest"/> or
/// <see cref="IRemotableEvent"/> are deserialized.
/// </summary>
internal static class PayloadTypeResolver
{
    /// <summary>The type the name resolves to, or null when the name is empty, unknown, not loadable, or
    /// malformed (e.g. a bad assembly name that makes <see cref="Type.GetType(string, bool)"/> throw even with
    /// <c>throwOnError: false</c>).</summary>
    internal static Type? Resolve(string typeName) =>
        string.IsNullOrWhiteSpace(typeName) ? null : TryGetType(typeName);

    /// <summary>Attempts <see cref="Type.GetType(string, bool)"/> and converts load failures to null.</summary>
    private static Type? TryGetType(string typeName)
    {
        try
        {
            return Type.GetType(typeName, throwOnError: false);
        }
        catch (Exception ex) when (ex is FileLoadException or BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>True when the type is a remotable request or event.</summary>
    internal static bool IsRemotable(Type type) =>
        typeof(IRemotableRequest).IsAssignableFrom(type) || typeof(IRemotableEvent).IsAssignableFrom(type);
}
