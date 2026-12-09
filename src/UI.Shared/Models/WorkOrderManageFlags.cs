using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Services;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>
/// Resolved feature flags governing <see cref="Pages.WorkOrderManage"/> UI surfaces and available transitions.
/// </summary>
public sealed record WorkOrderManageFlags
{
    private static readonly HashSet<Type> WaitingOnVendorCommandTypes =
    [
        typeof(InProgressToWaitingOnVendorCommand),
        typeof(WaitingOnVendorToInProgressCommand),
        typeof(WaitingOnVendorToCancelledCommand)
    ];

    /// <summary>All-disabled baseline before initialization completes.</summary>
    public static WorkOrderManageFlags Default { get; } = new();

    /// <summary>Gets whether the Print link is displayed.</summary>
    public bool WorkOrderPrint { get; private init; }

    /// <summary>Gets whether the status change history timeline is loaded and displayed.</summary>
    public bool StatusHistory { get; private init; }

    /// <summary>Gets whether attachments are loaded and displayed.</summary>
    public bool WorkOrderAttachments { get; private init; }

    /// <summary>Gets whether the comments thread is loaded and displayed.</summary>
    public bool WorkOrderComments { get; private init; }

    /// <summary>Gets whether voice dictation buttons are displayed and initialized.</summary>
    public bool VoiceDictation { get; private init; }

    /// <summary>Gets whether read-aloud speech buttons are displayed.</summary>
    public bool SpeechReadAloud { get; private init; }

    /// <summary>Gets whether waiting-on-vendor state transitions are offered.</summary>
    public bool WaitingOnVendor { get; private init; }

    /// <summary>Gets whether the per-work-order AI chat panel is displayed.</summary>
    public bool WorkOrderChat { get; private init; }

    /// <summary>Gets whether the assignee-picker A/B experiment runs (variant B for bucketed users).</summary>
    public bool AbAssignPicker { get; private init; }

    /// <summary>Evaluates all manage page flags using <paramref name="featureFlags"/>.</summary>
    public static async Task<WorkOrderManageFlags> LoadAsync(IFeatureFlags featureFlags) => new()
    {
        WorkOrderPrint = await featureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderPrint),
        StatusHistory = await featureFlags.IsEnabledAsync(FeatureFlagNames.StatusHistory),
        WorkOrderAttachments = await featureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderAttachments),
        WorkOrderComments = await featureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderComments),
        VoiceDictation = await featureFlags.IsEnabledAsync(FeatureFlagNames.VoiceDictation),
        SpeechReadAloud = await featureFlags.IsEnabledAsync(FeatureFlagNames.SpeechReadAloud),
        WaitingOnVendor = await featureFlags.IsEnabledAsync(FeatureFlagNames.WaitingOnVendor),
        WorkOrderChat = await featureFlags.IsEnabledAsync(FeatureFlagNames.WorkOrderChat),
        AbAssignPicker = await featureFlags.IsEnabledAsync(FeatureFlagNames.AbAssignPicker)
    };

    /// <summary>Filters out waiting-on-vendor transitions when <see cref="WaitingOnVendor"/> is disabled.</summary>
    public IEnumerable<IStateCommand> FilterCommands(IEnumerable<IStateCommand> commands) =>
        FilterCommands(commands, WaitingOnVendor);

    /// <summary>Filters out waiting-on-vendor transitions unless <paramref name="includeWaitingOnVendor"/> is true.</summary>
    public static IEnumerable<IStateCommand> FilterCommands(
        IEnumerable<IStateCommand> commands,
        bool includeWaitingOnVendor) =>
        includeWaitingOnVendor ? commands : commands.Where(IsNotWaitingOnVendorCommand);

    private static bool IsNotWaitingOnVendorCommand(IStateCommand command) =>
        !WaitingOnVendorCommandTypes.Contains(command.GetType());
}
