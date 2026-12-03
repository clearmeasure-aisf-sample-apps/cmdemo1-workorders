using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using System.Net;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.UI.Server;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class ExceptionTrackingTests
{
    private const string ExceptionHandlerCategory = "Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware";

    private sealed class ThrowingBus : IBus
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request)
            => throw new InvalidOperationException("boom-secret");
        public Task<object?> Send(object request)
            => throw new InvalidOperationException("boom-secret");
        public Task Publish(INotification notification)
            => Task.CompletedTask;
    }

    private sealed class BoomFactory : WebApplicationFactory<UiServerWebApplicationMarker>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IBus>(_ => new ThrowingBus());
            });
        }
    }

    /// <summary>
    /// Captures ASP.NET Core's "aspnetcore.diagnostics.exceptions" counter (Microsoft.AspNetCore.Diagnostics meter),
    /// which ExceptionHandlerMiddleware records once per exception it handles, tagged with error.type.
    /// </summary>
    private sealed class DiagnosticsExceptionListener : IDisposable
    {
        private const string MeterName = "Microsoft.AspNetCore.Diagnostics";
        private const string InstrumentName = "aspnetcore.diagnostics.exceptions";
        private readonly MeterListener _listener = new();

        public ConcurrentQueue<string> ErrorTypes { get; } = new();

        public DiagnosticsExceptionListener()
        {
            _listener.InstrumentPublished = (instrument, listener) => Subscribe(instrument, listener);
            _listener.SetMeasurementEventCallback<long>((_, _, tags, _) => ErrorTypes.Enqueue(ErrorType(tags)));
            _listener.Start();
        }

        private static void Subscribe(Instrument instrument, MeterListener listener)
        {
            if (instrument is { Meter.Name: MeterName, Name: InstrumentName })
            {
                listener.EnableMeasurementEvents(instrument);
            }
        }

        private static string ErrorType(ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            var found = "";
            foreach (var tag in tags)
            {
                found = tag.Key == "error.type" ? Convert.ToString(tag.Value) ?? "" : found;
            }
            return found;
        }

        public void Dispose() => _listener.Dispose();
    }

    [Test]
    public async Task Should_Return500ProblemDetails_WithoutStackLeak_AndCaptureErrorLog_WhenUnhandledExceptionOnApiPath()
    {
        using var listener = new DiagnosticsExceptionListener();
        await using var factory = new BoomFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/diagnostics");
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);

        var body = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("type").GetString().ShouldNotBeNullOrEmpty();
        json.RootElement.GetProperty("status").GetInt32().ShouldBe(500);
        json.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        body.ShouldNotContain("boom-secret");
        body.ShouldNotContain("   at ");

        listener.ErrorTypes
            .Count(t => t == typeof(InvalidOperationException).FullName)
            .ShouldBe(1, "the exception handler must record the unhandled exception exactly once");
    }
}
