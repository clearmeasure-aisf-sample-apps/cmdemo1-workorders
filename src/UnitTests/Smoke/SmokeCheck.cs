// ReSharper disable ClassNeverInstantiated.Global, UnusedAutoPropertyAccessor.Global -- instantiated and set by System.Text.Json from smoke-checks.json
namespace ClearMeasure.Bootcamp.UnitTests.Smoke;

/// <summary>One entry of <c>scripts/smoke/smoke-checks.json</c>.</summary>
public record SmokeCheck(string Name, string Path)
{
    /// <summary>Expected HTTP status code.</summary>
    public int ExpectStatus { get; init; }

    /// <summary>Exact expected first line of the response body.</summary>
    public string? ExpectFirstLine { get; init; }

    /// <summary>Substring expected to appear in the response body.</summary>
    public string? ExpectBodyContains { get; init; }

    /// <summary>Name of a JSON property expected to be present and non-empty.</summary>
    public string? ExpectJsonProperty { get; init; }
}
