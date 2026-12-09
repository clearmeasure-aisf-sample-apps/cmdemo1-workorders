using System.Text;

namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// Central runtime registry of all feature flags, their code defaults, and their parent-flag dependencies.
/// </summary>
public static class FeatureFlagCatalog
{
    private static readonly FeatureFlagDefinition[] Registered =
    [
        new(FeatureFlagNames.ShowPriorityBadges, DefaultEnabled: true),
        new(FeatureFlagNames.BuildingManagement, DefaultEnabled: false),
        new(FeatureFlagNames.VendorManagement, DefaultEnabled: false),
        new(FeatureFlagNames.EarlyAccessBanner, DefaultEnabled: false),
        new(FeatureFlagNames.DarkMode, DefaultEnabled: true),
        new(FeatureFlagNames.BoardView, DefaultEnabled: true),
        new(FeatureFlagNames.WorkOrderPrint, DefaultEnabled: true),
        new(FeatureFlagNames.StatusHistory, DefaultEnabled: true),
        new(FeatureFlagNames.WorkOrderComments, DefaultEnabled: true),
        new(FeatureFlagNames.SlaHealthCard, DefaultEnabled: true),
        new(FeatureFlagNames.Reports, DefaultEnabled: true),
        new(FeatureFlagNames.NotificationsPanel, DefaultEnabled: true),
        new(FeatureFlagNames.GlobalSearch, DefaultEnabled: true),
        new(FeatureFlagNames.TeamManagement, DefaultEnabled: true),
        new(FeatureFlagNames.WaitingOnVendor, DefaultEnabled: true),
        new(FeatureFlagNames.SavedSearchViews, DefaultEnabled: true),
        new(FeatureFlagNames.BulkActions, DefaultEnabled: true),
        new(FeatureFlagNames.WorkOrderAttachments, DefaultEnabled: true),
        new(FeatureFlagNames.CsvExport, DefaultEnabled: true),
        new(FeatureFlagNames.BulkImport, DefaultEnabled: true),
        new(FeatureFlagNames.DatedWorkOrders, DefaultEnabled: true),
        new(FeatureFlagNames.VoiceDictation, DefaultEnabled: true),
        new(FeatureFlagNames.SpeechReadAloud, DefaultEnabled: true),
        new(FeatureFlagNames.AiAssistant, DefaultEnabled: true),
        new(FeatureFlagNames.WorkOrderChat, DefaultEnabled: true, FeatureFlagNames.AiAssistant),
        new(FeatureFlagNames.WorkOrderAutoReformat, DefaultEnabled: true, FeatureFlagNames.AiAssistant),
        new(FeatureFlagNames.AiBotWorker, DefaultEnabled: true, FeatureFlagNames.AiAssistant),
        new(FeatureFlagNames.AiTranslation, DefaultEnabled: true, FeatureFlagNames.AiAssistant),
        new(FeatureFlagNames.McpServer, DefaultEnabled: true),
        new(FeatureFlagNames.GrpcApi, DefaultEnabled: true),
        new(FeatureFlagNames.RealtimeNotifications, DefaultEnabled: true),
        new(FeatureFlagNames.ApiTools, DefaultEnabled: true),
        new(FeatureFlagNames.StatusCountsApi, DefaultEnabled: true),
        new(FeatureFlagNames.AbAssignPicker, DefaultEnabled: false),
        new(FeatureFlagNames.ChaosFaultInjection, DefaultEnabled: false),
        new(FeatureFlagNames.RumBeacon, DefaultEnabled: false)
    ];

    private static readonly Dictionary<string, FeatureFlagDefinition> ByKey =
        Registered.ToDictionary(definition => definition.Key, StringComparer.Ordinal);

    /// <summary>Every catalog key, in registration order.</summary>
    public static IReadOnlyList<string> All { get; } =
        Registered.Select(definition => definition.Key).ToArray();

    /// <summary>Code default for <paramref name="key"/> when neither Octopus nor config specifies one.</summary>
    public static bool GetDefault(string key) =>
        ByKey.TryGetValue(key, out var definition) && definition.DefaultEnabled;

    /// <summary>
    /// Returns <paramref name="key"/> and all transitive parent flags in dependency order (parents first),
    /// guarding against cycles.
    /// </summary>
    public static IReadOnlyList<string> GetAllRequiredFlags(string key)
    {
        var ordered = new List<string>();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        CollectRequiredFlags(key, ordered, visited);
        return ordered;
    }

    private static IReadOnlyList<string> GetDependencies(string key) =>
        ByKey.TryGetValue(key, out var definition) ? definition.Dependencies : [];

    /// <summary>True when <paramref name="key"/> and all its transitive dependencies default to enabled.</summary>
    public static bool IsDefaultEnabledWithDependencies(string key) =>
        GetAllRequiredFlags(key).All(GetDefault);

    /// <summary>True when <paramref name="key"/> and all its transitive dependencies are enabled in <paramref name="flags"/>.</summary>
    public static bool IsEnabledInMap(IReadOnlyDictionary<string, bool> flags, string key) =>
        GetAllRequiredFlags(key).All(required => flags.TryGetValue(required, out var enabled) && enabled);

    /// <summary>Converts PascalCase or mixed-case names to kebab-case; preserves lowercase/kebab strings.</summary>
    public static string ToKebabCase(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (ShouldInsertHyphen(name, i, c))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(c));
        }

        return builder.ToString();
    }

    /// <summary>Converts a kebab-case key (e.g. <c>building-management</c>) to PascalCase.</summary>
    public static string ToPascalCase(string key)
    {
        var segments = key.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var builder = new StringBuilder(key.Length);
        foreach (var segment in segments)
        {
            builder.Append(char.ToUpperInvariant(segment[0]));
            if (segment.Length > 1)
            {
                builder.Append(segment[1..]);
            }
        }

        return builder.ToString();
    }

    private static bool ShouldInsertHyphen(string name, int index, char current) =>
        index > 0 && char.IsUpper(current) && !char.IsUpper(name[index - 1]) && name[index - 1] != '-';

    private static void CollectRequiredFlags(
        string key,
        List<string> ordered,
        HashSet<string> visited)
    {
        if (!visited.Add(key))
        {
            return;
        }

        foreach (var dependency in GetDependencies(key))
        {
            CollectRequiredFlags(dependency, ordered, visited);
        }

        ordered.Add(key);
    }
}
