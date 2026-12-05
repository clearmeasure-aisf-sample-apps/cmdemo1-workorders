using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Validates <see cref="LlmHealthCheckOptions"/>: the probe cache duration must be positive,
/// otherwise the app fails at startup instead of on a live request.
/// </summary>
public sealed class LlmHealthCheckOptionsValidator : IValidateOptions<LlmHealthCheckOptions>
{
    /// <summary>Returns a failed result naming <see cref="LlmHealthCheckOptions.CacheDuration"/> when the cache duration is not positive.</summary>
    public ValidateOptionsResult Validate(string? name, LlmHealthCheckOptions options)
    {
        var builder = new ValidateOptionsResultBuilder();
        if (options.CacheDuration <= TimeSpan.Zero)
        {
            builder.AddError("The cache duration must be a positive TimeSpan.", nameof(LlmHealthCheckOptions.CacheDuration));
        }
        return builder.Build();
    }
}
