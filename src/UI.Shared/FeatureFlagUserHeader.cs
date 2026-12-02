using System.Net.Http.Headers;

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

    /// <summary>Adds the encoded <paramref name="userName"/> to <paramref name="headers"/>; adds nothing for a blank name.</summary>
    public static void AddTo(HttpHeaders headers, string? userName)
    {
        if (!string.IsNullOrWhiteSpace(userName))
        {
            headers.TryAddWithoutValidation(Name, Encode(userName));
        }
    }

    /// <summary>
    /// Returns the username in <paramref name="headerValue"/>, or null when the value is missing, blank or longer
    /// than a stored username.
    /// </summary>
    public static string? Decode(string? headerValue) => WithinStoredLength(Unescape(headerValue));

    private static string Unescape(string? headerValue) => Uri.UnescapeDataString(headerValue ?? string.Empty).Trim();

    // The unsigned cast turns the empty string (length - 1 = -1) into a huge value, so one comparison accepts 1..max.
    private static string? WithinStoredLength(string userName) =>
        (uint)(userName.Length - 1) < MaxUserNameLength ? userName : null;
}
