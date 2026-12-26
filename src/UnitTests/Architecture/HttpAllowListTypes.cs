using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Client.HealthChecks;

namespace ClearMeasure.Bootcamp.UnitTests.Architecture;

/// <summary>
/// Master's HTTP single-API allow-list: the 45 payload types plus the two intake-parser queries (the server holds the model key) that had a FluentValidation
/// <c>IValidator&lt;T&gt;</c> registered (excluding the <c>WebServiceMessage</c> envelope).
/// </summary>
internal static class HttpAllowListTypes
{
    internal static readonly IReadOnlyList<string> MasterNames =
    [
        "ActiveVendorsQuery",
        "ApplicationChatQuery",
        "AssignedToCancelledCommand",
        "AssignedToInProgressCommand",
        "BuildingRoomSummaryQuery",
        "CloneWorkOrderCommand",
        "CreateDatedWorkOrdersCommand",
        "CreateTeamCommand",
        "CreateVendorCommand",
        "DeleteSearchViewCommand",
        "DeploymentIdentityQuery",
        "DraftToAssignedCommand",
        "EmployeeByUserNameQuery",
        "EmployeeGetAllQuery",
        "EmployeeWorkLoadQuery",
        "EmployeeWorkLoadSummaryQuery",
        "FeatureFlagsQuery",
        "HealthCheckRemotableRequest",
        "InProgressToAssignedCommand",
        "InProgressToCancelledCommand",
        "InProgressToCompleteCommand",
        "InProgressToWaitingOnVendorCommand",
        "NotificationsPanelQuery",
        "RecentWorkOrdersQuery",
        "RemoveAttachmentCommand",
        "SaveDraftCommand",
        "SaveSearchViewCommand",
        "SavedSearchViewsQuery",
        "ServerHealthCheckQuery",
        "SlaHealthQuery",
        "TeamsQuery",
        "UserLoggedInEvent",
        "VendorPendingWorkOrderCountQuery",
        "VendorsQuery",
        "WaitingOnVendorToCancelledCommand",
        "WaitingOnVendorToInProgressCommand",
        "WorkOrderAttachmentsQuery",
        "WorkOrderBuildingsQuery",
        "WorkOrderByNumberQuery",
        "WorkOrderCountByStatusQuery",
        "WorkOrderIntakeAvailableQuery",
        "WorkOrderIntakeQuery",
        "WorkOrderReportsQuery",
        "WorkOrderSearchSummaryQuery",
        "WorkOrderSpecificationQuery",
        "WorkOrderStatusHistoryQuery",
        "WorkOrdersByNumbersQuery"
    ];

    internal static IReadOnlyList<string> ConcreteRemotableTypeNames()
    {
        var assemblies = new[]
        {
            typeof(IRemotableRequest).Assembly,
            typeof(ServerHealthCheckQuery).Assembly,
            typeof(ChatClientConfigQuery).Assembly
        };

        return assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(IsConcreteRemotablePayload)
            .Select(type => type.Name)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool IsConcreteRemotablePayload(Type type) =>
        type is { IsClass: true, IsAbstract: false }
        && (typeof(IRemotableRequest).IsAssignableFrom(type)
            || typeof(IRemotableEvent).IsAssignableFrom(type));
}
