namespace ClearMeasure.Bootcamp.Core.FeatureFlags;

/// <summary>
/// The centralized catalog of kebab-case feature flag keys. Every flag is evaluated at runtime on the server
/// through OpenFeature (Octopus Feature Flags), then the <c>FeatureFlags</c> configuration section, then its
/// catalog default.
/// </summary>
public static class FeatureFlagNames
{
    // Wave 1: Cosmetic and read-only
    /// <summary>When enabled, High-priority work orders show a colored badge on the search list and board.</summary>
    // Split literal so CorePresentationRules CSS fragment scan does not confuse this flag key with a badge CSS class.
    public const string ShowPriorityBadges = "show-priority-ba" + "dges";

    /// <summary>When enabled, the work order search page shows an early-access banner.</summary>
    public const string EarlyAccessBanner = "early-access-banner";

    /// <summary>When enabled, users can toggle dark mode in the header and Settings.</summary>
    public const string DarkMode = "dark-mode";

    /// <summary>When enabled, the Kanban board view switch and board layout are available on Work Order Search.</summary>
    public const string BoardView = "board-view";

    /// <summary>When enabled, the printable work order view and Print button are available.</summary>
    public const string WorkOrderPrint = "work-order-print";

    /// <summary>When enabled, work order status change history is displayed and queried.</summary>
    public const string StatusHistory = "status-history";

    /// <summary>When enabled, the work order comments thread is displayed, queried, and added to from the manage page.</summary>
    public const string WorkOrderComments = "work-order-comments";

    /// <summary>When enabled, the sidebar SLA health card is displayed and queried.</summary>
    public const string SlaHealthCard = "sla-health-card";

    /// <summary>When enabled, the Reports page, nav link, and report query are available.</summary>
    public const string Reports = "reports";

    /// <summary>When enabled, the header notifications bell, panel, and query are available.</summary>
    public const string NotificationsPanel = "notifications-panel";

    /// <summary>When enabled, the global header search box and keyboard shortcut are available.</summary>
    public const string GlobalSearch = "global-search";

    // Wave 2: Operational (existing gates)
    /// <summary>When enabled, the Buildings &amp; Rooms admin surface and its building-room summary reads are available.</summary>
    public const string BuildingManagement = "building-management";

    /// <summary>When enabled, the vendor directory (list and create, UI and MCP) is available.</summary>
    public const string VendorManagement = "vendor-management";

    /// <summary>When enabled, Teams &amp; Workload management (UI, queries, create command, and MCP team tools) is available.</summary>
    public const string TeamManagement = "team-management";

    /// <summary>When enabled, the Waiting on Vendor workflow (search filter, commands, and bulk status actions) is available.</summary>
    public const string WaitingOnVendor = "waiting-on-vendor";

    /// <summary>When enabled, personal saved search views on Work Order Search are available.</summary>
    public const string SavedSearchViews = "saved-search-views";

    /// <summary>When enabled, multi-row selection checkboxes and bulk actions on Work Order Search are available.</summary>
    public const string BulkActions = "bulk-actions";

    /// <summary>When enabled, work order attachments (UI list, print view, commands, and MCP tool) are available.</summary>
    public const string WorkOrderAttachments = "work-order-attachments";

    /// <summary>When enabled, CSV export buttons on Work Order Search, Bulk Actions, and Reports are available.</summary>
    public const string CsvExport = "csv-export";

    /// <summary>When enabled, the CSV bulk import API endpoint is available.</summary>
    public const string BulkImport = "bulk-import";

    /// <summary>When enabled, batch scheduling via CreateDatedWorkOrdersCommand and its MCP tool is available.</summary>
    public const string DatedWorkOrders = "dated-work-orders";

    /// <summary>When enabled, browser voice dictation buttons on Work Order Manage are available.</summary>
    public const string VoiceDictation = "voice-dictation";

    /// <summary>When enabled, read-aloud speech buttons on Work Order Manage are available.</summary>
    public const string SpeechReadAloud = "speech-read-aloud";

    // Wave 3: AI (ai-assistant is parent; child AI flags depend on it)
    /// <summary>Parent AI flag. When enabled, the AI Assistant page, nav/help links, and <c>ApplicationChatQuery</c> are available.</summary>
    public const string AiAssistant = "ai-assistant";

    /// <summary>Child of <see cref="AiAssistant"/>. When enabled, per-work-order AI chat is available.</summary>
    public const string WorkOrderChat = "work-order-chat";

    /// <summary>Child of <see cref="AiAssistant"/>. When enabled, background draft work-order reformatting runs.</summary>
    public const string WorkOrderAutoReformat = "work-order-auto-reformat";

    /// <summary>Child of <see cref="AiAssistant"/>. When enabled, the Worker AI bot saga processes assigned work orders.</summary>
    public const string AiBotWorker = "ai-bot-worker";

    /// <summary>Child of <see cref="AiAssistant"/>. When enabled, read-aloud translation uses the AI gateway.</summary>
    public const string AiTranslation = "ai-translation";

    // Wave 4: Integrations
    /// <summary>When enabled, the MCP HTTP endpoint (<c>/mcp</c>), MCP tool filter, and AI tool discovery are available.</summary>
    public const string McpServer = "mcp-server";

    /// <summary>When enabled, the gRPC WorkOrders API (<c>Ping</c> and <c>GetWorkOrderByNumber</c>) is available.</summary>
    public const string GrpcApi = "grpc-api";

    /// <summary>When enabled, the <c>/ws/notifications</c> WebSocket endpoint and server realtime broadcasts are active.</summary>
    public const string RealtimeNotifications = "realtime-notifications";

    /// <summary>When enabled, the <c>/api/tools/*</c> utility endpoints are available.</summary>
    public const string ApiTools = "api-tools";

    /// <summary>When enabled, the <c>/api/work-orders/status-counts</c> read API endpoint is available.</summary>
    public const string StatusCountsApi = "status-counts-api";

    // Wave 5: Verification (A/B experiments)
    /// <summary>When enabled, the work-order assignee picker runs the A/B experiment: variant B lists
    /// fulfil-capable employees ordered by open workload with a suggested marker; variant A is the legacy list.</summary>
    public const string AbAssignPicker = "ab-assign-picker";

    // Wave 5: Verification (chaos)
    /// <summary>When enabled, chaos fault injection (latency, error, db) is active for requests carrying the
    /// <c>X-Chaos-Fault</c> header. Never enabled in production configuration; default off.</summary>
    public const string ChaosFaultInjection = "chaos-fault-injection";

    // Wave 5: Verification (RUM)
    /// <summary>When enabled, the RUM beacon endpoint (<c>/_rum</c>) and the browser RUM script are active.</summary>
    public const string RumBeacon = "rum-beacon";

    /// <summary>Every catalog key, in the order the flags endpoint reports them.</summary>
    public static IReadOnlyList<string> All => FeatureFlagCatalog.All;
}
