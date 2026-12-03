using ClearMeasure.Bootcamp.McpServer.Tools;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class McpWorkOrderToolSchemaTests
{
    private static readonly string[] ExpectedToolNames =
    [
        "list-work-orders",
        "get-work-order",
        "create-work-order",
        "create-dated-work-orders",
        "save-work-order",
        "update-work-order",
        "execute-work-order-command",
        "list-work-order-attachments"
    ];

    [Test]
    public void WorkOrderTools_Should_RegisterExpectedToolNames_When_RegisteredAsMcpTool()
    {
        // Register the tool exactly the way McpServerApplication does for the MCP server.
        var tools = RegisterWorkOrderTools();

        tools.Select(t => t.ProtocolTool.Name).ShouldBe(ExpectedToolNames, ignoreOrder: true);
    }

    [Test]
    public void CreateWorkOrder_Should_ExposeBuildingProperty_When_RegisteredAsMcpTool()
    {
        var tools = RegisterWorkOrderTools();
        var tool = tools.Single(t => t.ProtocolTool.Name == "create-work-order");

        tool.ProtocolTool.InputSchema.GetProperty("properties").TryGetProperty("building", out _).ShouldBeTrue();
    }

    [Test]
    public void UpdateWorkOrder_Should_ExposeBuildingProperty_When_RegisteredAsMcpTool()
    {
        var tools = RegisterWorkOrderTools();
        var tool = tools.Single(t => t.ProtocolTool.Name == "update-work-order");

        tool.ProtocolTool.InputSchema.GetProperty("properties").TryGetProperty("building", out _).ShouldBeTrue();
    }

    [Test]
    public void ExecuteWorkOrderCommand_Should_ExposeReasonProperty_When_RegisteredAsMcpTool()
    {
        var tools = RegisterWorkOrderTools();
        var tool = tools.Single(t => t.ProtocolTool.Name == "execute-work-order-command");

        tool.ProtocolTool.InputSchema.GetProperty("properties").TryGetProperty("reason", out _).ShouldBeTrue();
    }

    private static List<McpServerTool> RegisterWorkOrderTools()
    {
        var services = new ServiceCollection();
        services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new()
                {
                    Name = "ChurchBulletin",
                    Version = "1.0.0"
                };
            })
            .RegisterWorkOrderTools();

        using var provider = services.BuildServiceProvider();
        return provider.GetServices<McpServerTool>().ToList();
    }
}
