using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using ClearMeasure.Bootcamp.IntegrationTests.Api;
using ClearMeasure.Bootcamp.UnitTests.Smoke;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
[Explicit("Starts full app")]
public class PostDeploySmokeTests
{
    private DiagnosticsWebApplicationFactory? _factory;
    private HttpClient? _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new DiagnosticsWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [TestCaseSource(nameof(Checks))]
    public async Task CheckPasses(SmokeCheck check)
    {
        var response = await _client!.GetAsync(check.Path);
        response.StatusCode.ShouldBe((HttpStatusCode)check.ExpectStatus);
        var body = await response.Content.ReadAsStringAsync();
        FailureReason(check, body).ShouldBeNull();
    }

    private static IEnumerable<SmokeCheck> Checks => SmokeChecksFile.Load();

    /// <summary>Returns a failure reason, or null when the check passes.</summary>
    private static string? FailureReason(SmokeCheck check, string body)
    {
        string firstLine = body.Split('\n')[0];
        if (check.ExpectFirstLine is not null)
        {
            return firstLine == check.ExpectFirstLine ? null : $"first line is {firstLine}, expected {check.ExpectFirstLine}";
        }

        if (check.ExpectBodyContains is not null)
        {
            return body.Contains(check.ExpectBodyContains) ? null : $"body does not contain {check.ExpectBodyContains}";
        }

        if (check.ExpectJsonProperty is not null)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                var has = doc.RootElement.TryGetProperty(check.ExpectJsonProperty, out var prop);
                var nonEmpty = has && prop.ValueKind != JsonValueKind.Undefined && !string.IsNullOrEmpty(prop.ToString());
                return nonEmpty ? null : $"JSON property {check.ExpectJsonProperty} missing or empty";
            }
            catch (JsonException)
            {
                return "body is not JSON";
            }
        }

        return "no expectation defined";
    }
}
