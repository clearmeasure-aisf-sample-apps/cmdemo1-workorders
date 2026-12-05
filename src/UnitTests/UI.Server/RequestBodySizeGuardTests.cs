using ClearMeasure.Bootcamp.UI.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Server;

[TestFixture]
public class RequestBodySizeGuardTests
{
    private const long TwoMiB = 2L * 1024 * 1024;
    private const long TenMiB = 10L * 1024 * 1024;

    [TestCase(0, RequestBodySizeGuard.MinBytes)]
    [TestCase(-5, RequestBodySizeGuard.MinBytes)]
    [TestCase(4096, 4096)]
    [TestCase(long.MaxValue, RequestBodySizeGuard.CeilingBytes)]
    public void Clamp_KeepsTheCapInRange_When_Configured(long configured, long expected)
    {
        RequestBodySizeGuard.Clamp(configured).ShouldBe(expected);
    }

    [Test]
    public void Apply_SetsKestrelLimitToTwoMiB_When_SectionAbsent()
    {
        var limits = new KestrelServerOptions().Limits;

        RequestBodySizeGuard.Apply(limits, Configuration(new Dictionary<string, string?>()));

        limits.MaxRequestBodySize.ShouldBe(TwoMiB);
    }

    [Test]
    public void Apply_SetsConfiguredClampedLimit_When_SectionPresent()
    {
        var limits = new KestrelServerOptions().Limits;

        RequestBodySizeGuard.Apply(limits, Configuration(new Dictionary<string, string?>
        {
            ["RequestBodySizeGuard:MaxRequestBodyBytes"] = "0"
        }));

        limits.MaxRequestBodySize.ShouldBe(RequestBodySizeGuard.MinBytes);
    }

    [TestCase("/api/work-orders/bulk-import", TenMiB)]
    [TestCase("/api/v1.0/work-orders/bulk-import", TenMiB)]
    [TestCase("/api/blazor-wasm-single-api", TwoMiB)]
    [TestCase("/api/work-orders", TwoMiB)]
    [TestCase("/mcp", TwoMiB)]
    public void MaxFor_UsesTheBulkImportOverrideOnlyOnItsRoute(string path, long expected)
    {
        RequestBodySizeGuard.MaxFor(new PathString(path), new RequestBodySizeGuardOptions()).ShouldBe(expected);
    }

    [Test]
    public void MaxFor_ClampsTheBulkImportOverride_When_ConfiguredTooLarge()
    {
        var options = new RequestBodySizeGuardOptions { BulkImportMaxRequestBodyBytes = long.MaxValue };

        RequestBodySizeGuard.MaxFor(new PathString("/api/work-orders/bulk-import"), options)
            .ShouldBe(RequestBodySizeGuard.CeilingBytes);
    }

    [TestCase(null, false)]
    [TestCase(100L, false)]
    [TestCase(TwoMiB, false)]
    [TestCase(TwoMiB + 1, true)]
    public void IsOversize_ComparesDeclaredLength(long? contentLength, bool expected)
    {
        var request = new DefaultHttpContext().Request;
        request.ContentLength = contentLength;

        RequestBodySizeGuard.IsOversize(request, TwoMiB).ShouldBe(expected);
    }

    [Test]
    public async Task InvokeAsync_Answers413AndSkipsNext_When_DeclaredBodyIsOversize()
    {
        var context = PostContext("/api/blazor-wasm-single-api", TwoMiB + 1);
        var next = new NextRecorder();

        await RequestBodySizeGuard.InvokeAsync(context, next.Invoke, new RequestBodySizeGuardOptions());

        context.Response.StatusCode.ShouldBe(StatusCodes.Status413PayloadTooLarge);
        next.Calls.ShouldBe(0);
    }

    [Test]
    public async Task InvokeAsync_RaisesRequestLimitAndCallsNext_When_BulkImportUnderOverride()
    {
        var context = PostContext("/api/work-orders/bulk-import", TwoMiB + 1);
        var feature = new MaxBodySizeFeature();
        context.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);
        var next = new NextRecorder();

        await RequestBodySizeGuard.InvokeAsync(context, next.Invoke, new RequestBodySizeGuardOptions());

        next.Calls.ShouldBe(1);
        feature.MaxRequestBodySize.ShouldBe(TenMiB);
    }

    [Test]
    public async Task InvokeAsync_LeavesReadOnlyLimit_When_BodyAlreadyStarted()
    {
        var context = PostContext("/api/work-orders", 10);
        var feature = new MaxBodySizeFeature { IsReadOnly = true, MaxRequestBodySize = 7 };
        context.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);

        await RequestBodySizeGuard.InvokeAsync(context, _ => Task.CompletedTask, new RequestBodySizeGuardOptions());

        feature.MaxRequestBodySize.ShouldBe(7);
    }

    private static DefaultHttpContext PostContext(string path, long contentLength) =>
        new()
        {
            Request = { Method = HttpMethods.Post, Path = path, ContentLength = contentLength },
            Response = { Body = new MemoryStream() }
        };

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private sealed class MaxBodySizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly { get; init; }
        public long? MaxRequestBodySize { get; set; }
    }
}
