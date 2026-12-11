using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.Events;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Server.Grpc;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using Grpc.Core;
using MediatR;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared;

[TestFixture]
public partial class Wave4FeatureFlagsTests
{
    [TestCase(FeatureFlagNames.McpServer)]
    [TestCase(FeatureFlagNames.GrpcApi)]
    [TestCase(FeatureFlagNames.RealtimeNotifications)]
    [TestCase(FeatureFlagNames.ApiTools)]
    [TestCase(FeatureFlagNames.StatusCountsApi)]
    public void NewWave4Flags_Should_DefaultToEnabled(string key)
    {
        FeatureFlagCatalog.GetDefault(key).ShouldBeTrue();
    }

    [Test]
    public void FeatureFlagCatalog_Should_RegisterUniqueKebabCaseKeysWithValidDependencies()
    {
        FeatureFlagCatalog.All.Count.ShouldBe(36);
        FeatureFlagCatalog.All.Distinct(StringComparer.Ordinal).Count().ShouldBe(36);
        FeatureFlagCatalog.All.ShouldAllBe(key => KebabCaseRegex().IsMatch(key));
        FeatureFlagCatalog.All.ShouldAllBe(key => FeatureFlagCatalog.GetAllRequiredFlags(key).Last() == key);
    }

    [Test]
    public async Task ToolProvider_Should_ReturnEmptyToolsWithoutCallingMcp_When_McpServerIsOff()
    {
        var server = new ThrowingServer();
        var evaluator = new StubEvaluator(false);
        await using var provider = new ToolProvider(
            server,
            new UnusedHttpClientFactory(),
            NullLogger<ToolProvider>.Instance,
            evaluator);

        var tools = await provider.GetToolsAsync();

        tools.ShouldBeEmpty();
    }

    [Test]
    public async Task GrpcInterceptor_Should_ThrowPermissionDenied_When_GrpcApiIsOff()
    {
        var interceptor = new GrpcFeatureFlagInterceptor(new StubEvaluator(false));
        var context = CreateGrpcCallContext();
        var nextCalled = false;

        var ex = await Should.ThrowAsync<RpcException>(() =>
            interceptor.UnaryServerHandler("req", context, (_, _) =>
            {
                nextCalled = true;
                return Task.FromResult("ok");
            }));

        ex.StatusCode.ShouldBe(StatusCode.PermissionDenied);
        ex.Status.Detail.ShouldContain(FeatureFlagNames.GrpcApi);
        nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task GrpcInterceptor_Should_CallContinuation_When_GrpcApiIsOn()
    {
        var interceptor = new GrpcFeatureFlagInterceptor(new StubEvaluator(true));
        var context = CreateGrpcCallContext();

        var result = await interceptor.UnaryServerHandler("req", context, (_, _) => Task.FromResult("ok"));

        result.ShouldBe("ok");
    }

    [Test]
    public async Task WebSocketMiddleware_Should_Return403Problem_When_RealtimeNotificationsIsOff()
    {
        var context = CreateWebSocketHttpContext(enabled: false);
        var middleware = new RealtimeNotificationWebSocketMiddleware(_ => Task.CompletedTask, new RecordingHub());

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe((int)HttpStatusCode.Forbidden);
        context.Response.ContentType.ShouldBe("application/problem+json");
        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        doc.RootElement.GetProperty("feature").GetString().ShouldBe(FeatureFlagNames.RealtimeNotifications);
    }

    [Test]
    public async Task WebSocketMiddleware_Should_ReachUpgradeCheck_When_RealtimeNotificationsIsOn()
    {
        var context = CreateWebSocketHttpContext(enabled: true);
        var middleware = new RealtimeNotificationWebSocketMiddleware(_ => Task.CompletedTask, new RecordingHub());

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task ServerRealtimeBus_Should_RespectRealtimeNotificationsFlag(bool enabled, int expectedBroadcasts)
    {
        var hub = new RecordingHub();
        var bus = new ServerRealtimeBus(new StubMediator(), hub, new StubEvaluator(enabled));

        await bus.Publish(new UserLoggedInEvent("tlovejoy"));

        hub.Broadcasts.ShouldBe(expectedBroadcasts);
    }

    [Test]
    public async Task WriteFeatureDisabledProblemAsync_Should_Write403ProblemJsonNamingFeature()
    {
        var context = new DefaultHttpContext
        {
            Request = { Path = "/mcp" },
            Response = { Body = new MemoryStream() }
        };

        await McpServerApplication.WriteFeatureDisabledProblemAsync(context, FeatureFlagNames.McpServer);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        context.Response.ContentType.ShouldBe("application/problem+json");
        context.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(context.Response.Body);
        doc.RootElement.GetProperty("feature").GetString().ShouldBe(FeatureFlagNames.McpServer);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KebabCaseRegex();

    private static ServerCallContext CreateGrpcCallContext() => new StubServerCallContext();

    private sealed class StubServerCallContext : ServerCallContext
    {
        protected override string MethodCore => "WorkOrders/Ping";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "127.0.0.1";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => new();
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new(null, new Dictionary<string, List<AuthProperty>>());
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
            throw new NotSupportedException();
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }

    private static DefaultHttpContext CreateWebSocketHttpContext(bool enabled)
    {
        var services = new SingleServiceProvider(typeof(IFeatureFlagEvaluator), new StubEvaluator(enabled));
        return new DefaultHttpContext
        {
            RequestServices = services,
            Request = { Path = RealtimeNotificationWebSocketMiddleware.Path },
            Response = { Body = new MemoryStream() }
        };
    }

    private sealed class SingleServiceProvider(Type serviceType, object instance) : IServiceProvider
    {
        public object? GetService(Type requestedType) => requestedType == serviceType ? instance : null;
    }

    private sealed class StubEvaluator(bool enabled) : IFeatureFlagEvaluator
    {
        public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default) =>
            Task.FromResult(enabled);

        public Task<bool> IsEnabledAsync(
            string featureName,
            string? userName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(enabled);
    }

    private sealed class ThrowingServer : IServer
    {
        public IFeatureCollection Features => throw new InvalidOperationException("MCP endpoint should not be queried.");

        public Task StartAsync<TContext>(IHttpApplication<TContext> application, CancellationToken cancellationToken)
            where TContext : notnull => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void Dispose()
        {
        }
    }

    private sealed class UnusedHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            throw new InvalidOperationException("HTTP client should not be created.");
    }

    private sealed class StubMediator : IMediator
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest => throw new NotSupportedException();

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification => Task.CompletedTask;

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(
            object request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class RecordingHub : IRealtimeNotificationHub
    {
        public int ConnectionCount => 0;
        public int Broadcasts { get; private set; }

        public Guid Register(System.Net.WebSockets.WebSocket socket) => Guid.Empty;

        public void Remove(Guid id)
        {
        }

        public Task BroadcastRemotableEventAsync(IRemotableEvent @event, CancellationToken cancellationToken = default)
        {
            Broadcasts++;
            return Task.CompletedTask;
        }
    }
}
