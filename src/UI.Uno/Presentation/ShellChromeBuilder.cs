using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Builds NavigationView menu items, SLA health card, and notifications panel content for <see cref="Shell"/>.</summary>
public static class ShellChromeBuilder
{
    /// <summary>Constructs the workspace, queue, and admin navigation items matching feature flags and user role.</summary>
    public static async Task<IReadOnlyList<object>> BuildNavItemsAsync(
        Employee? currentUser,
        WorkOrderSearchSummary? summary,
        IFeatureFlags flags)
    {
        var items = new List<object>
        {
            new NavigationViewItemHeader { Content = "Workspace" },
            CreateNavItem("Dashboard", "/", Symbol.Home, nameof(NavMenu.Elements.Dashboard))
        };

        if (currentUser is null)
        {
            return items;
        }

        await AddSignedInNavItemsAsync(items, currentUser, summary, flags);
        return items;
    }

    private static async Task AddSignedInNavItemsAsync(
        List<object> items,
        Employee user,
        WorkOrderSearchSummary? summary,
        IFeatureFlags flags)
    {
        items.Add(CreateNavItem(WithBadge("Work Orders", summary?.OpenCount), "/workorder/search", Symbol.List, nameof(NavMenu.Elements.Search)));
        if (user.CanCreateWorkOrder())
        {
            items.Add(CreateNavItem("New Request", "/workorder/manage?mode=New", Symbol.Add, nameof(NavMenu.Elements.NewWorkOrder)));
        }

        if (await flags.IsEnabledAsync(FeatureFlagNames.AiAssistant))
        {
            items.Add(CreateNavItem("AI Assistant", "/ai-agent", Symbol.Message, nameof(NavMenu.Elements.AiAgent)));
        }

        AddQueueNavItems(items, user, summary);
        await AddAdminNavItemsAsync(items, flags);
    }

    private static void AddQueueNavItems(List<object> items, Employee user, WorkOrderSearchSummary? summary)
    {
        var encoded = Uri.EscapeDataString(user.UserName);
        items.Add(new NavigationViewItemHeader { Content = "My Queue" });
        items.Add(CreateNavItem(WithBadge("Assigned to Me", summary?.AssignedToMeTotal), $"/workorder/search?Assignee={encoded}", Symbol.Contact, nameof(NavMenu.Elements.WorkOrdersAssignedToMe)));
        items.Add(CreateNavItem("Created by Me", $"/workorder/search?Creator={encoded}", Symbol.People, nameof(NavMenu.Elements.MyWorkOrders)));
        items.Add(CreateNavItem(WithBadge("In Progress", summary?.InProgressCount), $"/workorder/search?Status={WorkOrderStatus.InProgress.Key}", Symbol.Play, nameof(NavMenu.Elements.AllWorkOrdersInProgress)));
        items.Add(CreateNavItem(WithBadge("Overdue", summary?.OverdueCount), "/workorder/search?OverdueOnly=true", Symbol.Important, nameof(NavMenu.Elements.Overdue)));
    }

    private static async Task AddAdminNavItemsAsync(List<object> items, IFeatureFlags flags)
    {
        items.Add(new NavigationViewItemHeader { Content = "Administration" });
        if (await flags.IsEnabledAsync(FeatureFlagNames.BuildingManagement))
        {
            items.Add(CreateNavItem("Buildings & Rooms", "/admin/buildings", Symbol.Library, nameof(NavMenu.Elements.BuildingsAndRooms)));
        }

        if (await flags.IsEnabledAsync(FeatureFlagNames.TeamManagement)
            || await flags.IsEnabledAsync(FeatureFlagNames.VendorManagement))
        {
            items.Add(CreateNavItem("Teams & Vendors", "/admin/teams", Symbol.People, nameof(NavMenu.Elements.TeamsAndVendors)));
        }

        if (await flags.IsEnabledAsync(FeatureFlagNames.Reports))
        {
            items.Add(CreateNavItem("Reports", "/reports", Symbol.FourBars, nameof(NavMenu.Elements.Reports)));
        }

        items.Add(CreateNavItem("Settings", "/settings", Symbol.Setting, nameof(NavMenu.Elements.Settings)));
    }

    private static string WithBadge(string label, int? count) => count.HasValue ? $"{label} ({count.Value})" : label;

    private static NavigationViewItem CreateNavItem(string label, string route, Symbol icon, string testId)
    {
        var item = new NavigationViewItem { Content = label, Icon = new SymbolIcon(icon), Tag = route };
        AutomationProperties.SetAutomationId(item, testId);
        AutomationProperties.SetName(item, label);
        return item;
    }

    /// <summary>Populates the sidebar SLA health card when enabled.</summary>
    public static async Task PopulateSlaCardAsync(Border host, IBus bus, IFeatureFlags flags)
    {
        if (!await flags.IsEnabledAsync(FeatureFlagNames.SlaHealthCard))
        {
            host.Visibility = Visibility.Collapsed;
            return;
        }

        host.Visibility = Visibility.Visible;
        var panel = new StackPanel { Spacing = 4 };
        AutomationProperties.SetAutomationId(panel, nameof(SlaHealthCard.Elements.SlaHealthCard));
        panel.Children.Add(new TextBlock { Text = "SLA Health", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });

        try
        {
            var health = await bus.Send(new SlaHealthQuery());
            var detail = BuildSlaSummary(health);
            panel.Children.Add(detail);
        }
        catch (Exception)
        {
            panel.Children.Add(new TextBlock { Text = "SLA data unavailable" });
        }

        host.Child = panel;
    }

    private static TextBlock BuildSlaSummary(SlaHealth health)
    {
        if (!health.CurrentMonthPercentage.HasValue)
        {
            var empty = new TextBlock { Text = "No closed work orders yet.", TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetAutomationId(empty, nameof(SlaHealthCard.Elements.SlaHealthNoData));
            return empty;
        }

        var comparison = SlaCalculator.Trend(health.CurrentMonthPercentage, health.LastMonthPercentage);
        var trend = SlaTrendFormatter.Format(comparison);
        var summary = trend is null
            ? $"{health.CurrentMonthPercentage.Value:0}% on time"
            : $"{health.CurrentMonthPercentage.Value:0}% on time · {trend}";
        return new TextBlock { Text = summary, TextWrapping = TextWrapping.Wrap };
    }

    /// <summary>Loads overdue and due-soon notifications into the header bell badge and flyout.</summary>
    public static async Task PopulateNotificationsAsync(
        NotificationsChromeTarget target,
        IBus bus,
        IFeatureFlags flags,
        string userName)
    {
        if (!await flags.IsEnabledAsync(FeatureFlagNames.NotificationsPanel))
        {
            return;
        }

        target.Container.Children.Clear();
        try
        {
            var data = await bus.Send(new NotificationsPanelQuery(userName));
            var items = data.OverdueAndDueToday
                .Concat(data.NewlyAssignedLast7Days)
                .Concat(data.CreatedByMeStatusChangedLast7Days)
                .DistinctBy(w => w.Id)
                .ToArray();
            target.Badge.Text = items.Length > 0 ? items.Length.ToString() : "";
            RenderNotificationItems(target, items);
        }
        catch (Exception)
        {
            target.Badge.Text = "";
        }
    }

    private static void RenderNotificationItems(NotificationsChromeTarget target, WorkOrder[] items)
    {
        target.Container.Children.Add(new TextBlock
        {
            Text = $"Notifications ({items.Length})",
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        });

        if (items.Length == 0)
        {
            target.Container.Children.Add(new TextBlock { Text = "No overdue or upcoming work orders." });
            return;
        }

        foreach (var order in items.Take(8))
        {
            var link = new HyperlinkButton { Content = $"WO-{order.Number}: {order.Title}" };
            link.Click += (_, _) => target.Router.NavigateTo($"/workorder/manage/{order.Number}?mode=Edit");
            target.Container.Children.Add(link);
        }
    }
}
