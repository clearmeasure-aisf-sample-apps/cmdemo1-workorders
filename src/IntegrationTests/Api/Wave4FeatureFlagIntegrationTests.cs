using System.Net;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text.Json;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.McpServer;
using ClearMeasure.Bootcamp.UI.Server.Grpc;
using ClearMeasure.Bootcamp.UI.Server.Notifications;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace ClearMeasure.Bootcamp.IntegrationTests.Api;

[TestFixture]
public class Wave4FeatureFlagIntegrationTests
{
    [TestCase("/api/tools/due-date-check?date=2025-01-15", FeatureFlagNames.ApiTools)]
    [TestCase("/api/v1.0/tools/due-date-check?date=2025-01-15", FeatureFlagNames.ApiTools)]
    [TestCase("/api/tools/work-order-statuses", FeatureFlagNames.ApiTools)]
    [TestCase("/api/v1.0/tools/work-order-statuses", FeatureFlagNames.ApiTools)]
    [TestCase("/api/work-orders/status-counts", FeatureFlagNames.StatusCountsApi)]
    [TestCase("/api/v1.0/work-orders/status-counts", FeatureFlagNames.StatusCountsApi)]
    public async Task GatedEndpoints_Should_Return403Problem_When_FlagIsOff(string path, string flagKey)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, flagKey);
    }

    [TestCase("/api/tools/due-date-check?date=2025-01-15", FeatureFlagNames.ApiTools)]
    [TestCase("/api/tools/work-order-statuses", FeatureFlagNames.ApiTools)]
    [TestCase("/api/work-orders/status-counts", FeatureFlagNames.StatusCountsApi)]
    public async Task GatedEndpoints_Should_Return200_When_FlagIsOn(string path, string flagKey)
    {
        await using var factory = new FeatureFlagTestFactory(flagKey, enabled: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task WorkOrderCountByStatusQuery_Should_KeepWorking_When_StatusCountsApiIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.StatusCountsApi, enabled: false);
        using var scope = factory.Services.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IBus>();

        var counts = await bus.Send(new WorkOrderCountByStatusQuery());

        counts.ShouldNotBeEmpty();
    }

    [Test]
    public async Task McpEndpoint_Should_Return403Problem_When_McpServerIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.McpServer, enabled: false);
        using var client = factory.CreateClient();
        using var request = CreateMcpInitializeRequest();

        using var response = await client.SendAsync(request);

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, FeatureFlagNames.McpServer);
    }

    [Test]
    public async Task McpEndpoint_Should_AcceptInitialize_When_McpServerIsOn()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.McpServer, enabled: true);
        using var client = factory.CreateClient();
        using var request = CreateMcpInitializeRequest();

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ToolProvider_InServerDi_Should_ReturnEmptyTools_When_McpServerIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.McpServer, enabled: false);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IToolProvider>();

        var tools = await provider.GetToolsAsync();

        tools.ShouldBeEmpty();
    }

    [Test]
    public async Task StandaloneMcpHost_Should_Return403Problem_When_McpServerIsOff()
    {
        var sqlitePath = Path.Combine(Path.GetTempPath(), $"mcp-flag-{Guid.NewGuid():N}.db");
        await using var app = McpServerApplication.BuildApplication(["--http"], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SqlConnectionString"] = $"Data Source={sqlitePath}",
                [$"FeatureFlags:{FeatureFlagNames.McpServer}"] = "false"
            });
        });
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var request = CreateMcpInitializeRequest();

        using var response = await client.SendAsync(request);

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, FeatureFlagNames.McpServer);
        await app.StopAsync();
    }

    [Test]
    public async Task GrpcService_Should_ThrowPermissionDenied_When_GrpcApiIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.GrpcApi, enabled: false);
        using var channel = CreateGrpcChannel(factory);
        var client = new WorkOrders.WorkOrdersClient(channel);

        var pingEx = await Should.ThrowAsync<RpcException>(async () => await client.PingAsync(new PingRequest()));
        var getEx = await Should.ThrowAsync<RpcException>(async () =>
            await client.GetWorkOrderByNumberAsync(new GetWorkOrderByNumberRequest { Number = "WO-1" }));

        pingEx.StatusCode.ShouldBe(StatusCode.PermissionDenied);
        getEx.StatusCode.ShouldBe(StatusCode.PermissionDenied);
    }

    [Test]
    public async Task GrpcService_Should_ReplyOk_When_GrpcApiIsOn()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.GrpcApi, enabled: true);
        using var channel = CreateGrpcChannel(factory);
        var client = new WorkOrders.WorkOrdersClient(channel);

        var reply = await client.PingAsync(new PingRequest());

        reply.Message.ShouldBe("ok");
    }

    [Test]
    public async Task RealtimeNotifications_Should_Return403Problem_When_FlagIsOff()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.RealtimeNotifications, enabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(RealtimeNotificationWebSocketMiddleware.Path);

        await FeatureFlagTestFactory.ShouldBeForbiddenFeatureAsync(response, FeatureFlagNames.RealtimeNotifications);
    }

    [Test]
    public async Task RealtimeNotifications_Should_AcceptWebSocket_When_FlagIsOn()
    {
        await using var factory = new FeatureFlagTestFactory(FeatureFlagNames.RealtimeNotifications, enabled: true);
        var wsClient = factory.Server.CreateWebSocketClient();

        using var socket = await wsClient.ConnectAsync(
            new Uri(factory.Server.BaseAddress, RealtimeNotificationWebSocketMiddleware.Path),
            CancellationToken.None);

        socket.State.ShouldBe(WebSocketState.Open);
        socket.Abort();
    }

    private static HttpRequestMessage CreateMcpInitializeRequest()
    {
        var body = JsonSerializer.Serialize(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2024-11-05",
                capabilities = new { },
                clientInfo = new { name = "test", version = "1.0" }
            }
        });
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return request;
    }

    private static GrpcChannel CreateGrpcChannel(FeatureFlagTestFactory factory)
    {
        using var client = factory.CreateClient();
        return GrpcChannel.ForAddress(client.BaseAddress!, new GrpcChannelOptions
        {
            HttpHandler = factory.Server.CreateHandler(),
            HttpVersion = new Version(2, 0),
            DisposeHttpClient = true
        });
    }
}
