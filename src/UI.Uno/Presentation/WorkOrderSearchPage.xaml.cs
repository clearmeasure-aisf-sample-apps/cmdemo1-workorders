using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Work order search page supporting filters, chips, sorting, table/board views, paging, bulk actions, saved views, and CSV export.</summary>
public sealed partial class WorkOrderSearchPage : UserControl
{
    private readonly IBus _bus;
    private readonly IUserSession _userSession;
    private readonly IFeatureFlags _featureFlags;
    private readonly ChurchCalendar _calendar;
    private readonly WorkOrderBulkActionService _bulkActions;
    private readonly WorkOrderSearchState _searchState;
    private readonly AppRouter _router;
    private readonly WorkOrderRowSelection _selection = new();
    private WorkOrderSearchFlags _flags = WorkOrderSearchFlags.Default;
    private WorkOrderSearchUrlState _state = WorkOrderSearchUrlState.Default;
    private WorkOrderSearchResultRow[] _rawResults = [];
    private WorkOrderSearchResultRow[] _sortedResults = [];
    private List<SelectListItem> _users = [];
    private Employee? _currentUser;
    private bool _suppressEvents;

    /// <summary>Creates the search page from initial URL query parameters.</summary>
    public WorkOrderSearchPage(IServiceProvider services, Dictionary<string, string?> initialQuery)
    {
        InitializeComponent();
        _bus = services.GetRequiredService<IBus>();
        _userSession = services.GetRequiredService<IUserSession>();
        _featureFlags = services.GetRequiredService<IFeatureFlags>();
        _calendar = services.GetRequiredService<ChurchCalendar>();
        _bulkActions = services.GetRequiredService<WorkOrderBulkActionService>();
        _searchState = services.GetRequiredService<WorkOrderSearchState>();
        _router = services.GetRequiredService<AppRouter>();
        BrowserInterop.SetTitle("Search - .NET Conf Work Orders");
        _ = InitializeAsync(WorkOrderSearchUrlState.FromQuery(initialQuery));
    }

    private async Task InitializeAsync(WorkOrderSearchUrlState initialState)
    {
        try
        {
            _flags = await WorkOrderSearchFlags.LoadAsync(_featureFlags);
            ApplyFlagVisibility();
            await LoadFilterOptionsAsync();
            _currentUser = await _userSession.GetCurrentUserAsync();
            NewWorkOrderButton.Visibility = _currentUser?.CanCreateWorkOrder() == true ? Visibility.Visible : Visibility.Collapsed;
            await LoadSummaryAsync();
            var effective = !initialState.HasAnyFilter && _searchState.AssignedToMe
                ? initialState with { AssignedToMe = true }
                : initialState;
            await ApplyStateAsync(effective, updateUrl: false);
            await LoadSavedViewsAsync();
        }
        catch (Exception ex)
        {
            EmptyResultsText.Text = $"Load error: {ex.Message}";
            EmptyResultsText.Visibility = Visibility.Visible;
        }
    }

    private void ApplyFlagVisibility()
    {
        EarlyAccessBanner.Visibility = _flags.EarlyAccessBanner ? Visibility.Visible : Visibility.Collapsed;
        ExportButton.Visibility = _flags.CsvExport ? Visibility.Visible : Visibility.Collapsed;
        SavedViewsButton.Visibility = _flags.SavedSearchViews ? Visibility.Visible : Visibility.Collapsed;
        WaitingOnVendorCheck.Visibility = _flags.WaitingOnVendor ? Visibility.Visible : Visibility.Collapsed;
        TableViewButton.Visibility = _flags.BoardView ? Visibility.Visible : Visibility.Collapsed;
        BoardViewButton.Visibility = _flags.BoardView ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task LoadFilterOptionsAsync()
    {
        var employees = await _bus.Send(new EmployeeGetAllQuery());
        _users = employees.Select(e => new SelectListItem(e.UserName, e.DisplayName)).ToList();
        var userList = new List<SelectListItem> { new("", "All") };
        userList.AddRange(_users);
        var statuses = new List<SelectListItem> { new("", "All") };
        statuses.AddRange(WorkOrderStatus.GetAllItems().Select(s => new SelectListItem(s.Key, s.Display)));
        var priorities = new List<SelectListItem> { new("", "All") };
        priorities.AddRange(Enum.GetNames<WorkOrderPriority>().Select(p => new SelectListItem(p, p)));
        var buildings = new List<SelectListItem> { new("", "All") };
        if (_flags.BuildingManagement) buildings.AddRange((await _bus.Send(new WorkOrderBuildingsQuery())).Select(b => new SelectListItem(b, b)));

        _suppressEvents = true;
        BindCombo(CreatorCombo, userList);
        BindCombo(AssigneeCombo, userList);
        BindCombo(StatusCombo, statuses);
        BindCombo(PriorityCombo, priorities);
        BindCombo(BuildingCombo, buildings);
        BindCombo(SortCombo, WorkOrderSearchSorter.Options.Select(o => new SelectListItem(o.Value, o.Text)).ToList());
        BindCombo(BulkAssignCombo, _users);
        _suppressEvents = false;
    }

    private static void BindCombo(ComboBox combo, List<SelectListItem> items)
    {
        combo.DisplayMemberPath = nameof(SelectListItem.Text);
        combo.ItemsSource = items;
        if (items.Count > 0) combo.SelectedIndex = 0;
    }

    private async Task ApplyStateAsync(WorkOrderSearchUrlState state, bool updateUrl)
    {
        _state = _flags.NormalizeState(state);
        _searchState.AssignedToMe = _state.AssignedToMe;
        _selection.Clear();
        SyncControlsFromState();
        if (updateUrl) _router.UpdateUrlOnly(_state.ToRelativeUri());
        await SearchAsync();
    }

    private void SyncControlsFromState()
    {
        _suppressEvents = true;
        SelectByValue(CreatorCombo, _state.Creator);
        SelectByValue(AssigneeCombo, _state.AssignedToMe ? _currentUser?.UserName : _state.Assignee);
        AssigneeCombo.IsEnabled = !_state.AssignedToMe;
        SelectByValue(StatusCombo, _state.Status);
        SelectByValue(PriorityCombo, _state.Priority?.ToString());
        SelectByValue(BuildingCombo, _state.Building);
        RoomTextBox.Text = _state.Room ?? "";
        AssignedToMeCheck.IsChecked = _state.AssignedToMe;
        OverdueOnlyCheck.IsChecked = _state.OverdueOnly;
        WaitingOnVendorCheck.IsChecked = _state.WaitingOnVendorOnly;
        SelectByValue(SortCombo, WorkOrderSearchSorter.OptionValue(_state.Sort, _state.Descending));
        _suppressEvents = false;
    }

    private static void SelectByValue(ComboBox combo, string? value)
    {
        if (combo.ItemsSource is not List<SelectListItem> items) return;
        var index = items.FindIndex(i => string.Equals(i.Value, value ?? "", StringComparison.OrdinalIgnoreCase));
        combo.SelectedIndex = index >= 0 ? index : 0;
    }

    private async Task SearchAsync()
    {
        try
        {
            var creator = await FindEmployeeAsync(_state.Creator);
            var assignee = await FindEmployeeAsync(_state.AssignedToMe ? _currentUser?.UserName : _state.Assignee);
            var workOrders = await _bus.Send(_state.ToSpecification(creator, assignee));
            _rawResults = workOrders.Select(wo => WorkOrderSearchResultRow.For(wo, _calendar)).ToArray();
            _sortedResults = WorkOrderSearchSorter.Sort(_rawResults, _state.Sort, _state.Descending);
            RenderCurrentView();
        }
        catch (Exception ex)
        {
            EmptyResultsText.Text = $"Search error: {ex.Message}";
            EmptyResultsText.Visibility = Visibility.Visible;
        }
    }

    private async Task<Employee?> FindEmployeeAsync(string? userName) =>
        string.IsNullOrWhiteSpace(userName) ? null : await _bus.Send(new EmployeeByUserNameQuery(userName));

    private void RenderCurrentView()
    {
        WorkOrderSearchRenderer.RenderChips(ActiveFiltersPanel, _state, EmployeeName, key => _ = ApplyStateAsync(WorkOrderFilterChips.Remove(_state, key), true));
        ExportButton.IsEnabled = _sortedResults.Length > 0;
        var isBoard = _flags.IsBoardView(_state);
        var page = WorkOrderSearchPager.GetPage(_sortedResults, _state.Page);
        ResultsCountPill.Text = isBoard ? ResultCountText.All(_sortedResults.Length).CountText : page.CountText;
        ResultsRangeText.Text = isBoard ? "" : $"{page.RangeText} · {_selection.Count} selected";
        EmptyResultsText.Visibility = _sortedResults.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ResultsHost.Children.Clear();
        if (_sortedResults.Length > 0) RenderResultsBody(isBoard, page);
        WorkOrderSearchRenderer.RenderPagination(PaginationPanel, page, isBoard, p => CommitView(_state with { Page = p }));
        RefreshBulkBar();
    }

    private void RenderResultsBody(bool isBoard, SearchResultPage page)
    {
        if (isBoard) WorkOrderSearchRenderer.RenderBoard(ResultsHost, _sortedResults, _router);
        else WorkOrderSearchRenderer.RenderTable(ResultsHost, page.Rows, new WorkOrderSearchTableContext(_selection, _flags, _router, RefreshBulkBar));
    }

    private void RefreshBulkBar()
    {
        var show = _flags.BulkActions && _selection.Count > 0 && !_flags.IsBoardView(_state);
        BulkBarPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show || _currentUser is null) return;
        BulkSelectedText.Text = $"{_selection.Count} selected";
        var selectedOrders = _sortedResults.Where(r => _selection.IsSelected(r.Number)).Select(r => r.WorkOrder);
        BindCombo(BulkStatusCombo, WorkOrderBulkActionService.ChangeStatusOptions(selectedOrders, _currentUser, _flags.WaitingOnVendor).Select(v => new SelectListItem(v, v)).ToList());
    }

    private async Task LoadSummaryAsync()
    {
        var summary = await _bus.Send(new WorkOrderSearchSummaryQuery(_currentUser?.UserName));
        WorkOrderSearchRenderer.RenderSummaryCards(SummaryCardsPanel, summary, card =>
            _ = ApplyStateAsync(WorkOrderSearchUrlState.ForCard(card) with { Sort = _state.Sort, Descending = _state.Descending, View = _state.View }, true));
    }

    private async Task LoadSavedViewsAsync()
    {
        if (!_flags.SavedSearchViews || _currentUser is null) return;
        SavedViewsList.Children.Clear();
        try
        {
            foreach (var view in await _bus.Send(new SavedSearchViewsQuery(_currentUser.UserName)))
            {
                var link = new HyperlinkButton { Content = view.Name };
                link.Click += (_, _) =>
                {
                    SavedViewsFlyout.Hide();
                    _ = ApplyStateAsync(WorkOrderSearchUrlState.FromQuery(AppRouter.ParseQuery("?" + view.Query)), true);
                };
                SavedViewsList.Children.Add(link);
            }
        }
        catch (Exception)
        {
            // Keep search usable if saved views query fails.
        }
    }

    private string EmployeeName(string userName) => _users.FirstOrDefault(u => u.Value == userName)?.Text ?? userName;

    private WorkOrderSearchUrlState ReadControlsState() => _state with
    {
        Creator = SelectedValue(CreatorCombo),
        Assignee = AssignedToMeCheck.IsChecked == true ? null : SelectedValue(AssigneeCombo),
        Status = SelectedValue(StatusCombo),
        Priority = Enum.TryParse<WorkOrderPriority>(SelectedValue(PriorityCombo), out var p) ? p : null,
        Building = SelectedValue(BuildingCombo),
        Room = string.IsNullOrWhiteSpace(RoomTextBox.Text) ? null : RoomTextBox.Text.Trim(),
        AssignedToMe = AssignedToMeCheck.IsChecked == true,
        OverdueOnly = OverdueOnlyCheck.IsChecked == true,
        WaitingOnVendorOnly = WaitingOnVendorCheck.IsChecked == true,
        Page = 1
    };

    private static string? SelectedValue(ComboBox combo) => combo.SelectedItem is SelectListItem { Value.Length: > 0 } item ? item.Value : null;

    private void CommitView(WorkOrderSearchUrlState next)
    {
        _state = next;
        _selection.Clear();
        _sortedResults = WorkOrderSearchSorter.Sort(_rawResults, next.Sort, next.Descending);
        _router.UpdateUrlOnly(next.ToRelativeUri());
        RenderCurrentView();
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e) { if (!_suppressEvents) _ = ApplyStateAsync(ReadControlsState(), true); }
    private void OnRoomChanged(object sender, RoutedEventArgs e) { if (!_suppressEvents) _ = ApplyStateAsync(ReadControlsState(), true); }
    private void OnToggleChanged(object sender, RoutedEventArgs e) { if (!_suppressEvents) _ = ApplyStateAsync(ReadControlsState(), true); }
    private void OnAssignedToMeClick(object sender, RoutedEventArgs e) { if (!_suppressEvents) _ = ApplyStateAsync(ReadControlsState(), true); }
    private void OnClearFiltersClick(object sender, RoutedEventArgs e) => _ = ApplyStateAsync(WorkOrderSearchUrlState.Default with { Sort = _state.Sort, Descending = _state.Descending, View = _state.View }, true);
    private void OnSortChanged(object sender, SelectionChangedEventArgs e) { if (_suppressEvents) return; var (c, d) = WorkOrderSearchSorter.ParseOption(SelectedValue(SortCombo)); CommitView(_state with { Sort = c, Descending = d, Page = 1 }); }
    private void OnTableViewClick(object sender, RoutedEventArgs e) => CommitView(_state with { View = SearchView.Table, Page = 1 });
    private void OnBoardViewClick(object sender, RoutedEventArgs e) => CommitView(_state with { View = SearchView.Board, Page = 1 });
    private void OnNewWorkOrderClick(object sender, RoutedEventArgs e) => _router.NavigateTo("/workorder/manage?mode=New");
    private void OnExportAllClick(object sender, RoutedEventArgs e) => BrowserInterop.DownloadCsv(WorkOrderCsvExporter.FileName(_calendar.Today), WorkOrderCsvExporter.ToCsv(_sortedResults));
    private void OnExportSelectedClick(object sender, RoutedEventArgs e) => BrowserInterop.DownloadCsv(WorkOrderCsvExporter.FileName(_calendar.Today), WorkOrderCsvExporter.ToCsv(_sortedResults.Where(r => _selection.IsSelected(r.Number))));
    private void OnClearSelectionClick(object sender, RoutedEventArgs e) { _selection.Clear(); RenderCurrentView(); }

    private async void OnBulkAssignClick(object sender, RoutedEventArgs e)
    {
        var assignee = SelectedValue(BulkAssignCombo);
        if (_currentUser is null || string.IsNullOrEmpty(assignee)) return;
        await FinishBulkAsync(await _bulkActions.AssignAsync(_selection.Numbers.ToArray(), assignee, _currentUser));
    }

    private async void OnBulkStatusClick(object sender, RoutedEventArgs e)
    {
        var verb = SelectedValue(BulkStatusCombo);
        if (_currentUser is null || string.IsNullOrEmpty(verb)) return;
        await FinishBulkAsync(await _bulkActions.ChangeStatusAsync(_selection.Numbers.ToArray(), verb, _currentUser));
    }

    private async Task FinishBulkAsync(BulkActionOutcome outcome)
    {
        BulkOutcomeText.Text = outcome.Text;
        _selection.Clear();
        await SearchAsync();
        await LoadSummaryAsync();
    }

    private async void OnSaveViewClick(object sender, RoutedEventArgs e)
    {
        if (_currentUser is null || string.IsNullOrWhiteSpace(SavedViewNameInput.Text)) return;
        await _bus.Send(new SaveSearchViewCommand(_currentUser.UserName, SavedViewNameInput.Text.Trim(), (_state with { Page = 1 }).ToQueryString()));
        SavedViewNameInput.Text = "";
        await LoadSavedViewsAsync();
    }
}
