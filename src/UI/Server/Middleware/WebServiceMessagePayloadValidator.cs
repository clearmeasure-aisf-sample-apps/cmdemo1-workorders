using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Messaging;
using FluentValidation;
using FluentValidation.Results;

namespace ClearMeasure.Bootcamp.UI.Server.Middleware;

/// <summary>
/// Validates the request a <see cref="WebServiceMessage"/> carries. The HTTP allow-list is the explicit
/// <see cref="IRemotableRequest"/> / <see cref="IRemotableEvent"/> markers; when a FluentValidation
/// <see cref="IValidator"/> is registered for the payload type it runs via the non-generic API. The payload
/// <see cref="Type"/> is resolved without instantiating it, and the allow-list is enforced before any
/// deserialization, so a client-supplied type name cannot run a constructor or property setter.
/// </summary>
internal static class WebServiceMessagePayloadValidator
{
    internal sealed record PayloadValidationResult(
        bool IsValid,
        IList<ValidationFailure> Errors,
        string? BadRequestDetail)
    {
        public static PayloadValidationResult Valid { get; } = new(true, Array.Empty<ValidationFailure>(), null);

        public static PayloadValidationResult BadRequest(string detail) => new(false, Array.Empty<ValidationFailure>(), detail);
    }

    internal static async Task<PayloadValidationResult> ValidateAsync(
        WebServiceMessage message,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var type = PayloadTypeResolver.Resolve(message.TypeName);
        if (type is null)
        {
            return PayloadValidationResult.BadRequest("Invalid message payload or type.");
        }

        if (!PayloadTypeResolver.IsRemotable(type))
        {
            return PayloadValidationResult.BadRequest(
                $"Type {type.FullName} is not a remotable request or event.");
        }

        object? payload;
        try
        {
            payload = JsonSerializer.Deserialize(message.Body, type, PayloadJsonOptions.Options)!;
        }
        catch (Exception ex) when (ex is JsonException or FormatException or InvalidOperationException or ArgumentNullException)
        {
            return PayloadValidationResult.BadRequest("Invalid message payload or type.");
        }

        return await ValidatePayloadAsync(payload, services, cancellationToken);
    }

    private static async Task<PayloadValidationResult> ValidatePayloadAsync(
        object payload,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var validator = ResolveValidator(payload, services);
        if (validator is null)
        {
            return PayloadValidationResult.Valid;
        }

        var result = await validator.ValidateAsync(new ValidationContext<object>(payload), cancellationToken);
        return result.IsValid
            ? PayloadValidationResult.Valid
            : new PayloadValidationResult(false, result.Errors, null);
    }

    private static IValidator? ResolveValidator(object payload, IServiceProvider services)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(payload.GetType());
        if (services.GetService(validatorType) is IValidator fromDi)
        {
            return fromDi;
        }

        return HttpEnvelopeFluentValidators.Resolve(payload, services);
    }
}
