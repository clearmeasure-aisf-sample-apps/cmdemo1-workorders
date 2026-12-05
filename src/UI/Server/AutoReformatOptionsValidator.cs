using Microsoft.Extensions.Options;

namespace ClearMeasure.Bootcamp.UI.Server;

/// <summary>
/// Validates <see cref="AutoReformatOptions"/>: both poll and retry delays must be positive,
/// otherwise the app fails at startup instead of on a live request.
/// </summary>
public sealed class AutoReformatOptionsValidator : IValidateOptions<AutoReformatOptions>
{
    /// <summary>Returns a failed result naming the offending property when a delay is not positive.</summary>
    public ValidateOptionsResult Validate(string? name, AutoReformatOptions options)
    {
        var builder = new ValidateOptionsResultBuilder();
        if (options.PollInterval <= TimeSpan.Zero)
        {
            builder.AddError("The poll interval must be a positive TimeSpan.", nameof(AutoReformatOptions.PollInterval));
        }
        if (options.ErrorRetryDelay <= TimeSpan.Zero)
        {
            builder.AddError("The error retry delay must be a positive TimeSpan.", nameof(AutoReformatOptions.ErrorRetryDelay));
        }
        return builder.Build();
    }
}
