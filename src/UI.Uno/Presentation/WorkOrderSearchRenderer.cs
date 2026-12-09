using System.Globalization;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Renders search summary cards, filter chips, table rows, board columns, and pagination for <see cref="WorkOrderSearchPage"/>.</summary>
public static class WorkOrderSearchRenderer
{
    /// <summary>Renders clickable summary KPI cards above the search filters.</summary>
    public static void RenderSummaryCards(StackPanel host, WorkOrderSearchSummary summary, Action<SummaryCard> onCardSelected)
    {
        host.Children.Clear();
        AddSummaryCard(host, $"Open: {summary.OpenCount}", nameof(WorkOrderSummaryCards.Elements.SummaryCardOpen), () => onCardSelected(SummaryCard.Open));
        AddSummaryCard(host, $"Assigned to me: {summary.AssignedToMeTotal}", nameof(WorkOrderSummaryCards.Elements.SummaryCardAssignedToMe), () => onCardSelected(SummaryCard.AssignedToMe));
        AddSummaryCard(host, $"Overdue: {summary.OverdueCount}", nameof(WorkOrderSummaryCards.Elements.SummaryCardOverdue), () => onCardSelected(SummaryCard.Overdue));
        AddSummaryCard(host, $"Due this week: {summary.DueThisWeekCount}", nameof(WorkOrderSummaryCards.Elements.SummaryCardDueThisWeek), () => onCardSelected(SummaryCard.DueThisWeek));
        AddSummaryCard(host, $"Completed: {summary.CompletedLast30Days}", nameof(WorkOrderSummaryCards.Elements.SummaryCardCompleted), () => onCardSelected(SummaryCard.Completed));
    }

    private static void AddSummaryCard(StackPanel host, string label, string testId, Action onClick)
    {
        var button = new Button { Content = label };
        AutomationProperties.SetAutomationId(button, testId);
        button.Click += (_, _) => onClick();
        host.Children.Add(button);
    }

    /// <summary>Renders removable active-filter chips.</summary>
    public static void RenderChips(
        StackPanel host,
        WorkOrderSearchUrlState state,
        Func<string, string> resolveName,
        Action<FilterChipKey> onRemove)
    {
        host.Children.Clear();
        host.Children.Add(new TextBlock { Text = "Active:", VerticalAlignment = VerticalAlignment.Center });
        var chips = WorkOrderFilterChips.Build(state, resolveName);
        if (chips.Count == 0)
        {
            host.Children.Add(new TextBlock { Text = "None", VerticalAlignment = VerticalAlignment.Center });
            return;
        }

        foreach (var chip in chips)
        {
            var button = new Button { Content = $"{chip.Label} ×" };
            AutomationProperties.SetAutomationId(button, $"{nameof(WorkOrderSearch.Elements.ActiveFilterChip)}{chip.Key}");
            button.Click += (_, _) => onRemove(chip.Key);
            host.Children.Add(button);
        }
    }

    /// <summary>Renders the paged work order table.</summary>
    public static void RenderTable(
        StackPanel host,
        IReadOnlyList<WorkOrderSearchResultRow> rows,
        WorkOrderSearchTableContext context)
    {
        foreach (var row in rows)
        {
            host.Children.Add(BuildTableRow(row, context));
        }
    }

    private static Border BuildTableRow(WorkOrderSearchResultRow row, WorkOrderSearchTableContext context)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Padding = new Thickness(8, 6, 8, 6) };
        if (context.Flags.BulkActions)
        {
            var check = new CheckBox { IsChecked = context.Selection.IsSelected(row.Number) };
            AutomationProperties.SetAutomationId(check, $"{nameof(WorkOrderSearch.Elements.RowCheckbox)}{row.Number}");
            check.Click += (_, _) =>
            {
                context.Selection.Toggle(row.Number);
                context.OnSelectionChanged();
            };
            line.Children.Add(check);
        }

        var link = new HyperlinkButton { Content = row.Number };
        AutomationProperties.SetAutomationId(link, $"{nameof(WorkOrderSearch.Elements.WorkOrderLink)}{row.Number}");
        link.Click += (_, _) => context.Router.NavigateTo($"/workorder/manage/{row.Number}?mode=Edit");
        line.Children.Add(link);
        line.Children.Add(Cell(row.Title ?? "", nameof(WorkOrderSearch.Elements.TitleCell), 240));
        line.Children.Add(Cell(row.Status.Display, nameof(WorkOrderSearch.Elements.StatusCell), 110));
        line.Children.Add(Cell(row.WorkOrder.Priority.ToString(), nameof(WorkOrderSearch.Elements.PriorityCell), 80));
        line.Children.Add(Cell(row.Assignee?.DisplayName ?? "", nameof(WorkOrderSearch.Elements.AssigneeCell), 140));
        line.Children.Add(Cell(row.WorkOrder.RoomNumber ?? "", nameof(WorkOrderSearch.Elements.RoomCell), 90));
        line.Children.Add(Cell(row.DueDateDisplay ?? "—", nameof(WorkOrderSearch.Elements.DueDateCell), 100));
        return new Border { BorderThickness = new Thickness(0, 0, 0, 1), Child = line };
    }

    /// <summary>Renders the Kanban status board view.</summary>
    public static void RenderBoard(StackPanel host, WorkOrderSearchResultRow[] rows, AppRouter router)
    {
        var board = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        AutomationProperties.SetAutomationId(board, nameof(WorkOrderSearch.Elements.BoardView));
        foreach (var column in WorkOrderBoard.Build(rows))
        {
            var colPanel = new StackPanel { Spacing = 8, Width = 240, Padding = new Thickness(12) };
            AutomationProperties.SetAutomationId(colPanel, $"{nameof(WorkOrderSearch.Elements.BoardColumn)}{column.Status.Key}");
            colPanel.Children.Add(new TextBlock { Text = $"{column.Status.Display} ({column.Cards.Length})", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            foreach (var row in column.Cards)
            {
                var cardBtn = new Button { Content = $"{row.Number}: {row.Title}", HorizontalAlignment = HorizontalAlignment.Stretch };
                AutomationProperties.SetAutomationId(cardBtn, $"{nameof(WorkOrderSearch.Elements.BoardCard)}{row.Number}");
                cardBtn.Click += (_, _) => router.NavigateTo($"/workorder/manage/{row.Number}?mode=Edit");
                colPanel.Children.Add(cardBtn);
            }

            board.Children.Add(new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = colPanel });
        }

        host.Children.Add(board);
    }

    /// <summary>Renders previous/page/next pagination buttons.</summary>
    public static void RenderPagination(StackPanel host, SearchResultPage page, bool isBoard, Action<int> onPage)
    {
        host.Children.Clear();
        if (isBoard || page.PageCount <= 1) return;

        var prev = new Button { Content = "Prev", IsEnabled = page.HasPrevious };
        AutomationProperties.SetAutomationId(prev, nameof(WorkOrderSearch.Elements.PagePrevButton));
        prev.Click += (_, _) => onPage(page.Page - 1);
        host.Children.Add(prev);

        foreach (var pageNum in page.PageNumbers)
        {
            var btn = new Button { Content = pageNum.ToString(CultureInfo.InvariantCulture) };
            AutomationProperties.SetAutomationId(btn, $"{nameof(WorkOrderSearch.Elements.PageButton)}{pageNum}");
            btn.Click += (_, _) => onPage(pageNum);
            host.Children.Add(btn);
        }

        var next = new Button { Content = "Next", IsEnabled = page.HasNext };
        AutomationProperties.SetAutomationId(next, nameof(WorkOrderSearch.Elements.PageNextButton));
        next.Click += (_, _) => onPage(page.Page + 1);
        host.Children.Add(next);
    }

    private static TextBlock Cell(string text, string testId, double width)
    {
        var block = new TextBlock { Text = text, Width = width, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        AutomationProperties.SetAutomationId(block, testId);
        return block;
    }
}
