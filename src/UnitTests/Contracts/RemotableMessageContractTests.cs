using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.Contracts;

/// <summary>
/// Contract tests guarding the Blazor WASM consumer-to-server message boundary. During a rolling
/// deploy the cached WASM client still posts <see cref="WebServiceMessage"/> payloads built against the
/// old server, so renaming/moving a remotable type or a property must fail the build here first.
/// </summary>
public class RemotableMessageContractTests
{
    private const string RegenerateHint =
        "dotnet test src/UnitTests -c Release --filter \"FullyQualifiedName~RemotableMessageContractTests.ShouldRegenerateContract\"";

    /// <summary>Loads the committed contract, or an empty list when the file is absent (discovery must not throw).</summary>
    private static IReadOnlyList<RemotableTypeContract> LoadContract() =>
        File.Exists(RemotableContractBuilder.ContractPath)
            ? RemotableContractBuilder.Load(RemotableContractBuilder.ContractPath)
            : [];

    /// <summary>The committed contract file must exist; a missing file is a failure, not a zero-case pass.</summary>
    [Test]
    public void ShouldHaveACommittedContractFile()
    {
        File.Exists(RemotableContractBuilder.ContractPath).ShouldBe(true,
            $"Contract file missing at {RemotableContractBuilder.ContractPath}. Regenerate it by running: {RegenerateHint}");
    }

    /// <summary>
    /// Membership is recorded in the contract file itself, so discovery never resolves a type:
    /// a removed type fails this one case instead of crashing discovery.
    /// </summary>
    [TestCaseSource(nameof(ContractTypes))]
    public void ShouldKeepEveryPublishedMessageType(string typeName, bool implementsRequest, bool implementsEvent)
    {
        var type = RemotableContractBuilder.TryResolveType(typeName);

        type.ShouldNotBeNull($"Type '{typeName}' from the contract no longer resolves. Regenerate the contract: {RegenerateHint}");
        typeof(IRemotableRequest).IsAssignableFrom(type!).ShouldBe(implementsRequest,
            $"Type '{typeName}' no longer has the expected IRemotableRequest membership.");
        typeof(IRemotableEvent).IsAssignableFrom(type!).ShouldBe(implementsEvent,
            $"Type '{typeName}' no longer has the expected IRemotableEvent membership.");
    }

    [TestCaseSource(nameof(ContractProperties))]
    public void ShouldKeepEveryPublishedProperty(string typeName, string propertyName, string propertyTypeName)
    {
        var type = RemotableContractBuilder.TryResolveType(typeName);

        type.ShouldNotBeNull($"Type '{typeName}' from the contract no longer resolves. Regenerate the contract: {RegenerateHint}");
        var property = type!.GetProperty(propertyName);

        property.ShouldNotBeNull($"Property '{propertyName}' was removed or renamed on '{typeName}'");
        var expectedType = RemotableContractBuilder.TryResolveType(propertyTypeName);

        property!.PropertyType.ShouldBe(expectedType, $"Property '{typeName}.{propertyName}' changed type");
    }

    [TestCaseSource(nameof(ContractTypeNames))]
    public void ShouldRoundTripASampleOfEachContractType(string typeName)
    {
        var type = RemotableContractBuilder.TryResolveType(typeName);

        type.ShouldNotBeNull($"Type '{typeName}' from the contract no longer resolves. Regenerate the contract: {RegenerateHint}");
        var roundTripped = new WebServiceMessage(RemotableContractBuilder.BuildMinimalInstance(type!)).GetBodyObject();

        roundTripped.GetType().ShouldBe(type);
    }

    [TestCaseSource(nameof(CurrentTypesNotInContract))]
    public void ShouldListNewMessageTypesInTheContract(string typeName)
    {
        var contractTypes = LoadContract().Select(entry => entry.TypeName).ToHashSet(StringComparer.Ordinal);

        contractTypes.Contains(typeName).ShouldBe(true,
            $"New remotable type '{typeName}' is not in the contract file. Regenerate it by running: {RegenerateHint}");
    }

    /// <summary>
    /// Rewrites <c>remotable-message-contract.json</c> from the current Core assembly.
    /// Run deliberately when a remotable type or property is added on purpose:
    /// <c>dotnet test src/UnitTests -c Release --filter "FullyQualifiedName~RemotableMessageContractTests.ShouldRegenerateContract"</c>
    /// </summary>
    [Test, Explicit("Rewrites the committed contract file")]
    public void ShouldRegenerateContract()
    {
        var contract = RemotableContractBuilder.BuildContract(typeof(IRemotableRequest).Assembly);

        RemotableContractBuilder.Write(RemotableContractBuilder.ContractPath, contract);
    }

    private static IEnumerable<object[]> ContractTypes()
    {
        return LoadContract()
            .Select(entry => new object[] { entry.TypeName, entry.IsRequest, entry.IsEvent })
            .Cast<object[]>();
    }

    private static IEnumerable<object[]> ContractTypeNames()
    {
        return LoadContract().Select(entry => entry.TypeName).Select(typeName => new object[] { typeName });
    }

    private static IEnumerable<object[]> ContractProperties()
    {
        return LoadContract()
            .SelectMany(entry => entry.Properties,
                (entry, property) => new object[] { entry.TypeName, property.Name, property.TypeName });
    }

    private static IEnumerable<object[]> CurrentTypesNotInContract()
    {
        var contractTypes = LoadContract().Select(entry => entry.TypeName).ToHashSet(StringComparer.Ordinal);
        return RemotableContractBuilder.GetRemotableTypes(typeof(IRemotableRequest).Assembly)
            .Select(RemotableContractBuilder.TypeName)
            .Where(typeName => !contractTypes.Contains(typeName))
            .Select(typeName => new object[] { typeName });
    }
}
