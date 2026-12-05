using System.Text.Json;

namespace ClearMeasure.Bootcamp.UI.Server.Middleware;

/// <summary>
/// The <see cref="JsonSerializerOptions"/> used to deserialize a <see cref="ClearMeasure.Bootcamp.Core.Messaging.WebServiceMessage"/>
/// payload once its type has passed the allow-list. Matches the options the original
/// <c>WebServiceMessage.GetBodyObject()</c> used, so the deserialized value is identical to before.
/// </summary>
internal static class PayloadJsonOptions
{
    /// <summary>General-culture, field-excluding JSON options.</summary>
    internal static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.General) { IncludeFields = false };
}
