using System.Globalization;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using IndexElements = ClearMeasure.Bootcamp.UI.Shared.Pages.Index.Elements;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Home dashboard showing KPI summary cards, status counts, and recent activity.</summary>
public sealed partial class HomePage : UserControl
{
    private readonly HomeModel _model;
    private readonly AppRouter _router;

    /// <summary>Creates the home page and begins loading the dashboard snapshot.</summary>
    public HomePage(IServiceProvider services)
    {
        InitializeComponent();
        _model = new HomeModel(services.GetRequiredService<IBus>(), services.GetRequiredService<IUserSession>());
        _router = services.GetRequiredService<AppRouter>();
        BrowserInterop.SetTitle(".NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var snapshot = await _model.Dashboard;
        if (snapshot is null || string.IsNullOrEmpty(snapshot.UserName))
        {
            SignInPromptText.Visibility = Visibility.Visible;
            SignedInContent.Visibility = Visibility.Collapsed;
            QuickActionsPanel.Visibility = Visibility.Collapsed;
            return;
        }

        SignInPromptText.Visibility = Visibility.Collapsed;
        SignedInContent.Visibility = Visibility.Visible;
        QuickActionsPanel.Visibility = Visibility.Visible;
        NewRequestButton.Visibility = snapshot.CanCreate ? Visibility.Visible : Visibility.Collapsed;

        RenderSummaryCards(snapshot.Summary);
        RenderStatusCards(snapshot.StatusCounts);
        RenderRecentActivity(snapshot.Recent);
    }

    private void RenderSummaryCards(WorkOrderSearchSummary? summary)
    {
        SummaryCardsPanel.Children.Clear();
        if (summary is null) return;

        AddKpiCard(SummaryCardsPanel, new("Open", summary.OpenCount, nameof(WorkOrderSummaryCards.Elements.SummaryCardOpen), WorkOrderSearchUrlState.ForCard(SummaryCard.Open).ToRelativeUri()));
        AddKpiCard(SummaryCardsPanel, new("Assigned to me", summary.AssignedToMeTotal, nameof(WorkOrderSummaryCards.Elements.SummaryCardAssignedToMe), WorkOrderSearchUrlState.ForCard(SummaryCard.AssignedToMe).ToRelativeUri()));
        AddKpiCard(SummaryCardsPanel, new("Overdue", summary.OverdueCount, nameof(WorkOrderSummaryCards.Elements.SummaryCardOverdue), WorkOrderSearchUrlState.ForCard(SummaryCard.Overdue).ToRelativeUri()));
        AddKpiCard(SummaryCardsPanel, new("Due this week", summary.DueThisWeekCount, nameof(WorkOrderSummaryCards.Elements.SummaryCardDueThisWeek), WorkOrderSearchUrlState.ForCard(SummaryCard.DueThisWeek).ToRelativeUri()));
        AddKpiCard(SummaryCardsPanel, new("Completed (30d)", summary.CompletedLast30Days, nameof(WorkOrderSummaryCards.Elements.SummaryCardCompleted), WorkOrderSearchUrlState.ForCard(SummaryCard.Completed).ToRelativeUri()));
    }

    private void RenderStatusCards(Dictionary<string, int>? statusCounts)
    {
        StatusCardsPanel.Children.Clear();
        if (statusCounts is null) return;

        foreach (var card in DashboardStatusCards.Build(statusCounts))
        {
            var route = new WorkOrderSearchUrlState { Status = card.Status.Key }.ToRelativeUri();
            var spec = new KpiCardSpec(card.Status.Display, card.Count, nameof(IndexElements.StatusCard) + card.Status.Key, route)
            {
                ValueTestId = nameof(IndexElements.StatusCardCount) + card.Status.Key
            };
            AddKpiCard(StatusCardsPanel, spec);
        }
    }

    private void AddKpiCard(StackPanel target, KpiCardSpec spec)
    {
        var countBlock = new TextBlock { Text = spec.Count.ToString(CultureInfo.InvariantCulture), FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold };
        if (spec.ValueTestId is not null)
        {
            AutomationProperties.SetAutomationId(countBlock, spec.ValueTestId);
        }

        var content = new StackPanel { Spacing = 4, MinWidth = 140 };
        content.Children.Add(new TextBlock { Text = spec.Label });
        content.Children.Add(countBlock);

        var button = new Button { Content = content, Padding = new Thickness(14, 10, 14, 10) };
        AutomationProperties.SetAutomationId(button, spec.TestId);
        button.Click += (_, _) => _router.NavigateTo(spec.Route);
        target.Children.Add(button);
    }

    private void RenderRecentActivity(WorkOrder[] recent)
    {
        RecentListPanel.Children.Clear();
        RecentEmptyText.Visibility = recent.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var order in recent)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            AutomationProperties.SetAutomationId(row, nameof(IndexElements.RecentActivityItem) + order.Number);
            var link = new HyperlinkButton { Content = $"WO-{order.Number}" };
            AutomationProperties.SetAutomationId(link, nameof(IndexElements.RecentActivityLink) + order.Number);
            link.Click += (_, _) => _router.NavigateTo($"/workorder/manage/{order.Number}?mode=Edit");
            row.Children.Add(link);
            row.Children.Add(new TextBlock { Text = order.Title ?? "", VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = FormatActivity(order), VerticalAlignment = VerticalAlignment.Center });
            RecentListPanel.Children.Add(row);
        }
    }

    private static string FormatActivity(WorkOrder order)
    {
        var activity = WorkOrderActivity.Latest(order);
        var when = activity is null
            ? ""
            : $"{WorkOrderActivityKindText.DisplayName(activity.Kind)} {activity.ChurchDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} · ";
        return when + order.Status.Display;
    }

    private void OnNewRequestClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/workorder/manage?mode=New");

    private void OnWorkOrdersClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/workorder/search");

    private void OnMyQueueClick(object sender, RoutedEventArgs e) =>
        _router.NavigateTo(WorkOrderSearchUrlState.ForCard(SummaryCard.AssignedToMe).ToRelativeUri());
}
