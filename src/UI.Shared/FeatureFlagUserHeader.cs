namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>
/// The request header that carries the signed-in username from the client to the server so feature flags are
/// evaluated for that user. Feature flags are not an authorization boundary: the header is as trusted as the
/// username picker on the login page.
/// </summary>
public static class FeatureFlagUserHeader
{
    /// <summary>Request header carrying the URL-encoded username.</summary>
    public const string Name = "X-Feature-Flag-User";

    /// <summary>Longest username the Employee table stores.</summary>
    private const int MaxUserNameLength = 100;

    /// <summary>URL-encodes <paramref name="userName"/> so any username is a valid header value.</summary>
    public static string Encode(string userName) => Uri.EscapeDataString(userName.Trim());

    /// <summary>
    /// Returns the username in <paramref name="headerValue"/>, or null when the value is missing, blank or longer
    /// than a stored username.
    /// </summary>
    public static string? Decode(string? headerValue)
    {
        var userName = string.IsNullOrWhiteSpace(headerValue) ? null : Uri.UnescapeDataString(headerValue).Trim();
        return userName is { Length: > 0 and <= MaxUserNameLength } ? userName : null;
    }
}
