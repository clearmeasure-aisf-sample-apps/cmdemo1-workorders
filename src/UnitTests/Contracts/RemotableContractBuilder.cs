using System.Reflection;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;

namespace ClearMeasure.Bootcamp.UnitTests.Contracts;

/// <summary>
/// Builds the committed remotable-message contract from Core-assembly reflection, so tests can
/// compare the live model against <c>remotable-message-contract.json</c> and regenerate it.
/// </summary>
public static class RemotableContractBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Full type-name-plus-assembly string, exactly as <see cref="ClearMeasure.Bootcamp.Core.Messaging.WebServiceMessage"/> builds it.</summary>
    public static string TypeName(Type type)
    {
        return type.FullName + ", " + type.Assembly.GetName().Name;
    }

    /// <summary>Resolves a recorded <c>FullName, AssemblyName</c> string; null when the type no longer exists.</summary>
    public static Type? TryResolveType(string typeName)
    {
        return Type.GetType(typeName);
    }

    /// <summary>Every concrete Core type implementing <see cref="IRemotableRequest"/> or <see cref="IRemotableEvent"/>.</summary>
    public static IReadOnlyList<Type> GetRemotableTypes(Assembly assembly)
    {
        return assembly.GetTypes()
            .Where(IsRemotable)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Builds the contract model for every remotable type in the given assembly.</summary>
    public static IReadOnlyList<RemotableTypeContract> BuildContract(Assembly assembly)
    {
        return GetRemotableTypes(assembly)
            .Select(type => new RemotableTypeContract(
                TypeName(type),
                GetSerializedProperties(type).ToList(),
                typeof(IRemotableRequest).IsAssignableFrom(type),
                typeof(IRemotableEvent).IsAssignableFrom(type)))
            .ToList();
    }

    /// <summary>Wire-contract properties: public instance properties with a public setter or init accessor, sorted by name.</summary>
    private static IReadOnlyList<RemotablePropertyContract> GetSerializedProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .Where(IsWireContractProperty)
            .OrderBy(property => property.Name, StringComparer.Ordinal)
            .Select(property => new RemotablePropertyContract(property.Name, TypeName(property.PropertyType)))
            .ToList();
    }

    /// <summary>Serializes the contract to deterministic, pretty-printed JSON.</summary>
    private static string Serialize(IReadOnlyList<RemotableTypeContract> contract)
    {
        return JsonSerializer.Serialize(contract, JsonOptions);
    }

    /// <summary>Loads a previously serialized contract from disk.</summary>
    public static IReadOnlyList<RemotableTypeContract> Load(string path)
    {
        return JsonSerializer.Deserialize<List<RemotableTypeContract>>(File.ReadAllText(path))!;
    }

    /// <summary>Writes the contract to disk, or leaves the existing file untouched when it already matches.</summary>
    public static void Write(string path, IReadOnlyList<RemotableTypeContract> contract)
    {
        var text = Serialize(contract) + Environment.NewLine;
        if (File.Exists(path) && File.ReadAllText(path) == text)
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>
    /// Builds a minimal instance of a remotable type for round-trip tests: the public constructor
    /// filled with per-type defaults (records with primary-constructor properties included).
    /// </summary>
    public static object BuildMinimalInstance(Type type)
    {
        var constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)[0];
        var arguments = constructor.GetParameters().Select(BuildArgument).ToArray();
        return constructor.Invoke(arguments);
    }

    private static object BuildArgument(ParameterInfo parameter)
    {
        return parameter.ParameterType.IsValueType
            ? Activator.CreateInstance(parameter.ParameterType)!
            : null!;
    }

    /// <summary>Absolute path to the committed contract JSON under <c>src/UnitTests/Contracts</c>.</summary>
    public static string ContractPath
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "src", "ChurchBulletin.sln")))
            {
                directory = directory.Parent;
            }

            return Path.Combine(directory!.FullName, "src", "UnitTests", "Contracts", "remotable-message-contract.json");
        }
    }

    /// <summary>A wire-contract property is deserializable by <c>System.Text.Json</c>: a public setter or an init accessor.</summary>
    private static bool IsWireContractProperty(PropertyInfo property)
    {
        var setter = property.SetMethod;
        return setter is not null && (setter.IsPublic || IsInitAccessor(setter));
    }

    /// <summary>True when the setter is an <c>init</c> accessor: non-public, non-protected, non-assembly.</summary>
    private static bool IsInitAccessor(MethodInfo setter)
    {
        return setter is { IsPublic: false, IsFamily: false, IsAssembly: false, IsFamilyAndAssembly: false };
    }

    private static bool IsRemotable(Type type)
    {
        return type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            && (typeof(IRemotableRequest).IsAssignableFrom(type) || typeof(IRemotableEvent).IsAssignableFrom(type));
    }
}
