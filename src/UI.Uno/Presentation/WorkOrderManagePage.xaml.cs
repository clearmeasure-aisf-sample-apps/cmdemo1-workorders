using System.Globalization;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Create and edit page for work orders with state command execution, AI intake, chat, attachments, and history.</summary>
public sealed partial class WorkOrderManagePage : UserControl
{
    private readonly IBus _bus;
    private readonly IUserSession _userSession;
    private readonly IWorkOrderBuilder _builder;
    private readonly ITranslationService _translation;
    private readonly IFeatureFlags _featureFlags;
    private readonly TimeProvider _clock;
    private readonly ChurchCalendar _calendar;
    private readonly AppRouter _router;
    private readonly WorkOrderChangeHub _changeHub;
    private readonly StateCommandList _stateCommands = new();
    private readonly string? _routeId;
    private readonly EditMode _mode;
    private AssigneeExperiment? _experiment;
    private WorkOrderManageFlags _flags = WorkOrderManageFlags.Default;
    private WorkOrderManageModel _model = new();
    private WorkOrderCommandButtons _commandButtons = WorkOrderCommandButtons.None;
    private IReadOnlyList<AssigneeOption> _userOptions = [];
    private WorkOrder? _workOrder;
    private Employee? _currentUser;
    private bool _submitting;

    /// <summary>Creates the work order manage page for a new draft or existing work order number.</summary>
    public WorkOrderManagePage(IServiceProvider services, string? id, string? mode)
    {
        InitializeComponent();
        _bus = services.GetRequiredService<IBus>();
        _userSession = services.GetRequiredService<IUserSession>();
        _builder = services.GetRequiredService<IWorkOrderBuilder>();
        _translation = services.GetRequiredService<ITranslationService>();
        _featureFlags = services.GetRequiredService<IFeatureFlags>();
        _clock = services.GetRequiredService<TimeProvider>();
        _calendar = services.GetRequiredService<ChurchCalendar>();
        _router = services.GetRequiredService<AppRouter>();
        _changeHub = services.GetRequiredService<WorkOrderChangeHub>();
        _routeId = id;
        _mode = string.Equals(mode, "edit", StringComparison.OrdinalIgnoreCase) ? EditMode.Edit : EditMode.New;
        ConfigureInputLimits();
        _ = LoadAsync(services.GetService<ILogger<WorkOrderManagePage>>());
    }

    private void ConfigureInputLimits()
    {
        TitleTextBox.MaxLength = WorkOrder.TitleMaxLength;
        DescriptionTextBox.MaxLength = WorkOrder.DescriptionMaxLength;
        InstructionsTextBox.MaxLength = WorkOrder.InstructionsMaxLength;
        BuildingTextBox.MaxLength = WorkOrder.BuildingMaxLength;
        FloorTextBox.MaxLength = WorkOrder.FloorMaxLength;
        RoomTextBox.MaxLength = WorkOrder.RoomNumberEntryMaxLength;
        ShelveReasonTextBox.MaxLength = InProgressToAssignedCommand.ReasonMaxLength;
        PriorityCombo.ItemsSource = Enum.GetValues<WorkOrderPriority>().ToList();
    }

    private async Task LoadAsync(ILogger? logger)
    {
        _flags = await WorkOrderManageFlags.LoadAsync(_featureFlags);
        _currentUser = await _userSession.GetCurrentUserAsync();
        if (_currentUser is null) { _router.NavigateTo("/login"); return; }

        var teamEnabled = await _featureFlags.IsEnabledAsync(FeatureFlagNames.TeamManagement);
        _experiment = new AssigneeExperiment(_bus, _clock, logger ?? NullLogger.Instance);
        _userOptions = await _experiment.LoadPickerOptionsAsync(_currentUser.UserName, _flags.AbAssignPicker, teamEnabled);
        _experiment.LogExposure();

        _workOrder = await FindOrCreateAsync(_mode, _routeId, _currentUser);
        _model = WorkOrderManageModel.For(_mode, _workOrder, _clock, _calendar);
        _commandButtons = new WorkOrderCommandButtons(_flags.FilterCommands(_stateCommands.GetValidStateCommands(_workOrder, _currentUser)));
        _model.IsReadOnly = !_commandButtons.Any;
        BrowserInterop.SetTitle(_mode == EditMode.New ? "New Work Order - .NET Conf Work Orders" : $"Work Order {_model.WorkOrderNumber} - .NET Conf Work Orders");
        PopulateControls();
        await PopulateSecondaryPanelsAsync();
    }

    private async Task<WorkOrder> FindOrCreateAsync(EditMode mode, string? number, Employee user)
    {
        if (mode != EditMode.New && !string.IsNullOrWhiteSpace(number)) return (await _bus.Send(new WorkOrderByNumberQuery(number)))!;
        var order = _builder.CreateNewWorkOrder(user);
        if (!string.IsNullOrEmpty(number)) order.Number = number;
        return order;
    }

    private void PopulateControls()
    {
        PopulateHeaderAndAssignee();
        PopulateTextAndDateFields();
        ApplyEditability();
        UpdateCharCounts();
        RenderCommandButtons();
    }

    private void PopulateHeaderAndAssignee()
    {
        WorkOrderNumberText.Text = _model.WorkOrderNumber ?? "";
        CreatorText.Text = _model.CreatorFullName ?? "";
        StatusText.Text = _workOrder?.FriendlyStatus ?? "";
        CopyNumberButton.Visibility = _workOrder is { Id: var id } && id != Guid.Empty ? Visibility.Visible : Visibility.Collapsed;
        PrintLinkButton.Visibility = _flags.WorkOrderPrint && _mode != EditMode.New ? Visibility.Visible : Visibility.Collapsed;
        AssigneeCombo.DisplayMemberPath = nameof(AssigneeOption.Text);
        AssigneeCombo.ItemsSource = _userOptions;
        SelectAssignee(_model.AssignedToUserName);
        AssigneeCombo.Visibility = _model.IsReadOnly ? Visibility.Collapsed : Visibility.Visible;
        AssigneeCombo.IsEnabled = _workOrder is null || _workOrder.CanReassign();
        AssigneeReadOnlyText.Visibility = _model.IsReadOnly ? Visibility.Visible : Visibility.Collapsed;
        AssigneeReadOnlyText.Text = _workOrder?.Assignee?.DisplayName ?? "";
    }

    private void PopulateTextAndDateFields()
    {
        TitleTextBox.Text = _model.Title ?? "";
        DescriptionTextBox.Text = _model.Description ?? "";
        InstructionsTextBox.Text = _model.Instructions ?? "";
        PriorityCombo.SelectedItem = _model.Priority;
        BuildingTextBox.Text = _model.Building ?? "";
        FloorTextBox.Text = _model.Floor ?? "";
        RoomTextBox.Text = _model.RoomNumber ?? "";
        CreatedDateText.Text = _model.CreatedDate ?? "";
        CreatedRelativeText.Text = _model.CreatedRelativeTime ?? "";
        AssignedDateText.Text = _model.AssignedDate ?? "";
        CompletedDateText.Text = _model.CompletedDate ?? "";
        DueDateTextBox.Text = _model.DueDateInput?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
        DueDateDisplayText.Text = _model.DueDateDisplay ?? "";
        DueDateTextBox.Visibility = _model.IsReadOnly ? Visibility.Collapsed : Visibility.Visible;
        DueDateDisplayText.Visibility = _model.IsReadOnly ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyEditability()
    {
        var editable = !_model.IsReadOnly;
        TitleTextBox.IsEnabled = DescriptionTextBox.IsEnabled = InstructionsTextBox.IsEnabled = editable;
        PriorityCombo.IsEnabled = BuildingTextBox.IsEnabled = FloorTextBox.IsEnabled = RoomTextBox.IsEnabled = editable;
        SpeakTitleButton.Visibility = SpeakDescriptionButton.Visibility = _flags.SpeechReadAloud ? Visibility.Visible : Visibility.Collapsed;
        ReadOnlyMessageText.Visibility = editable ? Visibility.Collapsed : Visibility.Visible;
        ShelveReasonPanel.Visibility = editable && _commandButtons.ShowsShelveReason ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SelectAssignee(string? userName)
    {
        for (var i = 0; i < _userOptions.Count; i++)
        {
            if (string.Equals(_userOptions[i].Value, userName ?? "", StringComparison.OrdinalIgnoreCase)) { AssigneeCombo.SelectedIndex = i; return; }
        }
    }

    private async Task PopulateSecondaryPanelsAsync()
    {
        if (_mode == EditMode.New && !_model.IsReadOnly)
        {
            await WorkOrderManagePanels.BuildIntakeBoxAsync(IntakeHost, _bus, draft =>
            {
                _model.ApplyIntake(draft, _userOptions.Select(o => o.Value));
                PopulateControls();
            });
        }

        SecondaryPanelsHost.Children.Clear();
        if (_workOrder is null || _currentUser is null) return;
        if (_flags.WorkOrderChat) SecondaryPanelsHost.Children.Add(WorkOrderManagePanels.BuildChatPanel(_bus, _workOrder, _currentUser.UserName));
        if (_flags.WorkOrderAttachments && _workOrder.Id != Guid.Empty) await WorkOrderManagePanels.AddAttachmentsAsync(SecondaryPanelsHost, _bus, _workOrder, _currentUser);
        if (_flags.StatusHistory && _workOrder.Id != Guid.Empty) await WorkOrderManagePanels.AddStatusHistoryAsync(SecondaryPanelsHost, _bus, _workOrder.Id);
    }

    private void RenderCommandButtons()
    {
        CommandButtonsPanel.Children.Clear();
        if (_model.IsReadOnly) return;

        foreach (var command in _commandButtons.Sorted)
        {
            var verb = command.TransitionVerbPresentTense;
            var btn = new Button
            {
                Content = verb,
                IsEnabled = !_submitting && !(command is DraftToAssignedCommand && string.IsNullOrEmpty(SelectedAssignee()))
            };
            AutomationProperties.SetAutomationId(btn, nameof(WorkOrderManage.Elements.CommandButton) + verb);
            btn.Click += (_, _) => _ = SubmitCommandAsync(verb);
            CommandButtonsPanel.Children.Add(btn);
        }
    }

    private async Task SubmitCommandAsync(string verb)
    {
        if (_submitting || _currentUser is null || !ReadAndValidateForm()) return;
        _submitting = true;
        RenderCommandButtons();

        try
        {
            var workOrder = await FindOrCreateAsync(_model.Mode, _model.WorkOrderNumber, _currentUser);
            var assignee = string.IsNullOrEmpty(_model.AssignedToUserName) ? null : await _bus.Send(new EmployeeByUserNameQuery(_model.AssignedToUserName));
            _model.ApplyTo(workOrder, assignee);
            _experiment?.LogConversion(workOrder, verb);
            var command = BuildStateCommand(workOrder, verb);
            if (command is null) return;

            var result = await _bus.Send(command);
            _changeHub.Publish(new WorkOrderChangedEvent(result));
            _router.NavigateTo("/workorder/search");
        }
        finally
        {
            _submitting = false;
            RenderCommandButtons();
        }
    }

    private bool ReadAndValidateForm()
    {
        _model.Title = TitleTextBox.Text?.Trim();
        _model.Description = DescriptionTextBox.Text?.Trim();
        _model.Instructions = InstructionsTextBox.Text;
        _model.AssignedToUserName = SelectedAssignee();
        _model.Priority = PriorityCombo.SelectedItem is WorkOrderPriority p ? p : WorkOrderPriority.Medium;
        _model.Building = BuildingTextBox.Text;
        _model.Floor = FloorTextBox.Text;
        _model.RoomNumber = RoomTextBox.Text;
        _model.ShelveReason = ShelveReasonTextBox.Text;
        if (!TryParseDueDate()) return false;
        var valid = !string.IsNullOrWhiteSpace(_model.Title) && !string.IsNullOrWhiteSpace(_model.Description);
        ValidationErrorText.Text = valid ? "" : "Title and Description are required.";
        ValidationErrorText.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
        return valid;
    }

    private bool TryParseDueDate()
    {
        var raw = DueDateTextBox.Text?.Trim();
        if (string.IsNullOrEmpty(raw)) { _model.DueDateInput = null; DueDateValidationText.Visibility = Visibility.Collapsed; return true; }
        var ok = DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed);
        if (ok) _model.DueDateInput = parsed;
        DueDateValidationText.Text = ok ? "" : "Due date must be YYYY-MM-DD.";
        DueDateValidationText.Visibility = ok ? Visibility.Collapsed : Visibility.Visible;
        return ok;
    }

    private IStateCommand? BuildStateCommand(WorkOrder workOrder, string verb)
    {
        var raw = SaveDraftCommand.WithPreviousRoomNumber(_stateCommands.GetMatchingCommand(workOrder, _currentUser!, verb), _model.OriginalRoomNumber);
        if (raw is SaveDraftCommand save) return save with { PreviousDueDate = _model.OriginalDueDate };
        if (raw is not InProgressToAssignedCommand shelve) return raw;
        var reason = _model.ShelveReason?.Trim() ?? "";
        var error = WorkOrderReasonRule.Validate(reason);
        ShelveReasonErrorText.Text = error ?? "";
        ShelveReasonErrorText.Visibility = error is null ? Visibility.Collapsed : Visibility.Visible;
        return error is null ? shelve with { Reason = reason } : null;
    }

    private string? SelectedAssignee() =>
        AssigneeCombo.SelectedItem is AssigneeOption { Value.Length: > 0 } opt ? opt.Value : null;

    private void UpdateCharCounts()
    {
        TitleCharCountText.Text = $"{WorkOrder.TitleMaxLength - (TitleTextBox.Text?.Length ?? 0)} characters remaining";
        DescriptionCharCountText.Text = $"{WorkOrder.DescriptionMaxLength - (DescriptionTextBox.Text?.Length ?? 0)} characters remaining";
    }

    private async Task SpeakAsync(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var lang = _currentUser?.PreferredLanguage ?? "en-US";
        var translated = await _translation.TranslateAsync(text, lang);
        BrowserInterop.SpeakText(translated, lang);
    }

    private void OnTitleChanged(object sender, TextChangedEventArgs e) => UpdateCharCounts();
    private void OnDescriptionChanged(object sender, TextChangedEventArgs e) => UpdateCharCounts();
    private void OnAssigneeChanged(object sender, SelectionChangedEventArgs e) => RenderCommandButtons();
    private void OnCopyNumberClick(object sender, RoutedEventArgs e) => BrowserInterop.CopyText(_model.WorkOrderNumber ?? "");
    private void OnPrintClick(object sender, RoutedEventArgs e) => _router.NavigateTo($"/workorder/print/{_model.WorkOrderNumber}");
    private void OnSpeakTitleClick(object sender, RoutedEventArgs e) => _ = SpeakAsync(TitleTextBox.Text);
    private void OnSpeakDescriptionClick(object sender, RoutedEventArgs e) => _ = SpeakAsync(DescriptionTextBox.Text);
}
