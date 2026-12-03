using ClearMeasure.Bootcamp.Core.Messaging;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Server.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server.Security;

/// <summary>
/// Proves the single-API payload allow-list resolves the <see cref="Type"/> before deserializing it, so a
/// client-supplied type name cannot run a constructor or property setter (STRIDE: Tampering / Elevation).
/// </summary>
[TestFixture]
public class InsecureDeserializationGuardTests
{
    [Test]
    public async Task Should_RejectWithoutInstantiating_WhenTypeIsNotRemotable()
    {
        StubSideEffectPayload.Constructions = 0;
        var message = new WebServiceMessage
        {
            TypeName = typeof(StubSideEffectPayload).AssemblyQualifiedName!,
            Body = "{}"
        };

        var result = await WebServiceMessagePayloadValidator.ValidateAsync(
            message, new ServiceCollection().BuildServiceProvider(), CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.BadRequestDetail.ShouldNotBeNullOrEmpty();
        StubSideEffectPayload.Constructions.ShouldBe(0);
    }

    [Test]
    [TestCase("Foo, Bad Assembly Name==")]
    [TestCase("A, B, Version=abc")]
    public async Task ShouldReturnBadRequest_WhenTypeNameHasMalformedAssemblyName(string typeName)
    {
        var message = new WebServiceMessage { TypeName = typeName, Body = "{}" };

        var result = await WebServiceMessagePayloadValidator.ValidateAsync(
            message, new ServiceCollection().BuildServiceProvider(), CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.BadRequestDetail.ShouldBe("Invalid message payload or type.");
    }

    [Test]
    public async Task Should_Reject_WhenTypeNameDoesNotResolve()
    {
        var message = new WebServiceMessage { TypeName = "No.Such.Type, NoSuchAssembly", Body = "{}" };

        var result = await WebServiceMessagePayloadValidator.ValidateAsync(
            message, new ServiceCollection().BuildServiceProvider(), CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.BadRequestDetail.ShouldBe("Invalid message payload or type.");
    }

    [Test]
    public async Task Should_Accept_WhenTypeIsRemotableRequest()
    {
        var message = new WebServiceMessage(new EmployeeGetAllQuery());

        var result = await WebServiceMessagePayloadValidator.ValidateAsync(
            message, new ServiceCollection().BuildServiceProvider(), CancellationToken.None);

        result.IsValid.ShouldBeTrue();
    }

    /// <summary>
    /// A payload whose constructor has an observable side effect; the allow-list must reject it without running
    /// that constructor. It is intentionally not a remotable request or event. Type.GetType resolves non-public nested types, so
    /// <see cref="Type.GetType(string, bool)"/> can resolve it by assembly-qualified name.
    /// </summary>
    private class StubSideEffectPayload
    {
        /// <summary>Count of times the constructor has run.</summary>
        public static int Constructions { get; set; }

        /// <summary>Constructor; increments <see cref="Constructions"/> so a test can prove it did not run.</summary>
        public StubSideEffectPayload() => Constructions++;
    }
}
