using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.FieldRules;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Palermo.BlazorMvc;
using Toolbelt.Blazor.SpeechRecognition;
using Toolbelt.Blazor.SpeechSynthesis;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

[Route("/workorder/manage/{id?}")]
public partial class WorkOrderManage : AppComponentBase, IAsyncDisposable
{
    private WorkOrder? _workOrder;
    private WorkOrder? _lastNotifiedWorkOrder;
    private WorkOrderRecords _records = WorkOrderRecords.None;
    private string? _shownPage;
    private string? _shelveReasonError;
    private Employee? _currentUser;
    private readonly StateCommandList _stateCommands = new();
    private string _preferredLanguage = "en-US";
    private WorkOrderDictation? _dictation;
    private bool _isSubmitting;
    private WorkOrder[] _possibleDuplicates = [];
    private CancellationTokenSource? _duplicateCheck;
    private WorkOrderManageFlags _flags = WorkOrderManageFlags.Default;
    private AssigneeExperiment _experiment = null!;

    [Inject] public IWorkOrderBuilder WorkOrderBuilder { get; set; } = null!;
    [Inject] public IUserSession UserSession { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] public ITranslationService TranslationService { get; set; } = null!;
    [Inject] public SpeechSynthesis SpeechSynthesis { get; set; } = null!;
    [Inject] public SpeechRecognition SpeechRecognition { get; set; } = null!;
    [Inject] public TimeProvider Clock { get; set; } = null!;
    [Inject] public ChurchCalendar Calendar { get; set; } = null!;
    [Inject] private IFeatureFlags FeatureFlags { get; set; } = null!;

    private DueDateUrgency CurrentDueDateUrgency =>
        _workOrder == null
            ? DueDateUrgency.None
            : DueDateUrgencyCalculator.Calculate(Model.DueDateInput, _workOrder.Status, Clock);

    private bool ShowPrintLink => _flags.WorkOrderPrint && IsExistingWorkOrder;

    private bool IsExistingWorkOrder => Model.Mode != EditMode.New;

    private string CurrentDueDateCssClass =>
        DueDateUrgencyPresenter.CssClass(CurrentDueDateUrgency);

    private string? CurrentDueDateUrgencyText =>
        DueDateUrgencyPresenter.ScreenReaderText(CurrentDueDateUrgency);

    private StatusPill? CurrentStatusPill =>
        _workOrder == null
            ? null
            : StatusPillPresenter.Present(_workOrder, CurrentDueDateUrgency == DueDateUrgency.Overdue);

    /// <summary>Advisory banner state: true only while a debounced check found open duplicates.</summary>
    private bool ShowsPossibleDuplicateWarning =>
        CanCheckPossibleDuplicates && _possibleDuplicates.Length > 0;

    /// <summary>True when the form is a new or draft work order the user can still edit.</summary>
    private bool CanCheckPossibleDuplicates =>
        !Model.IsReadOnly && (!IsExistingWorkOrder || _workOrder?.Status == WorkOrderStatus.Draft);

    public WorkOrderManageModel Model { get; set; } = new();
    private IReadOnlyList<AssigneeOption> UserOptions { get; set; } = [];
    private WorkOrderCommandButtons CommandButtons { get; set; } = WorkOrderCommandButtons.None;

    private string? SelectedCommand { get; set; }

    [Parameter] public string? Id { get; set; }

    [SupplyParameterFromQuery] public string? Mode { get; set; }
    private EditMode CurrentMode =>
        string.Equals(Mode, "edit", StringComparison.OrdinalIgnoreCase) ? EditMode.Edit : EditMode.New;

    protected override async Task OnInitializedAsync()
    {
        _flags = await WorkOrderManageFlags.LoadAsync(FeatureFlags);
        _dictation = CreateDictationIfEnabled();
        _experiment = new AssigneeExperiment(Bus, Clock, Logger);
        _currentUser = (await UserSession.GetCurrentUserAsync())!;
        _preferredLanguage = _currentUser.PreferredLanguage;
        var teamManagementEnabled = await FeatureFlags.IsEnabledAsync(FeatureFlagNames.TeamManagement);
        UserOptions = await _experiment.LoadPickerOptionsAsync(_currentUser.UserName, _flags.AbAssignPicker, teamManagementEnabled);
        _experiment.LogExposure();
        await LoadWorkOrder();
    }

    /// <summary>Whether a command button is disabled: while submitting, or Assign with no assignee selected.</summary>
    private bool IsCommandDisabled(IStateCommand command) => _isSubmitting || NeedsAssignee(command);

    /// <summary>True for the assign command when no assignee is selected.</summary>
    private bool NeedsAssignee(IStateCommand command) => command is DraftToAssignedCommand && string.IsNullOrEmpty(Model.AssignedToUserName);

    private WorkOrderDictation? CreateDictationIfEnabled() =>
        _flags.VoiceDictation
            ? new WorkOrderDictation(SpeechRecognition, AppendDictation, () => InvokeAsync(StateHasChanged), Logger)
            : null;

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        // Notify only when the loaded work order actually changes identity (e.g. after
        // LoadWorkOrder() completes for a new navigation), not on every render. Notifying
        // unconditionally on every render forced listeners of WorkOrderSelectedEvent (such as
        // WorkOrderChat) to reset their in-progress chat input/history and re-render after every
        // keystroke-driven re-render of this page, which is unnecessary churn and can interleave
        // with in-flight rendering of sibling components during rapid form edits.
        if (_workOrder != null && !ReferenceEquals(_workOrder, _lastNotifiedWorkOrder))
        {
            _lastNotifiedWorkOrder = _workOrder;
            EventBus.Notify(new WorkOrderSelectedEvent(_workOrder));
        }
        return base.OnAfterRenderAsync(firstRender);
    }

    /// <summary>Loads again when navigation reuses this page for another work order (for example after Clone).</summary>
    protected override Task OnParametersSetAsync() => _shownPage is null ? Task.CompletedTask : LoadIfNavigatedAsync();

    private Task LoadIfNavigatedAsync() => _shownPage == RequestedPage ? Task.CompletedTask : LoadWorkOrder();

    private string RequestedPage => $"{Id}?{Mode}";

    private async Task LoadWorkOrder()
    {
        _shownPage = RequestedPage;
        _shelveReasonError = null;
        CancelPendingDuplicateCheck();
        _possibleDuplicates = [];
        var currentUser = _currentUser!;
        var workOrder = await FindOrCreateWorkOrderAsync(CurrentMode, Id, currentUser);

        Model = WorkOrderManageModel.For(CurrentMode, workOrder, Clock, Calendar);
        CommandButtons = new WorkOrderCommandButtons(
            _flags.FilterCommands(_stateCommands.GetValidStateCommands(workOrder, currentUser)));
        Model.IsReadOnly = !CommandButtons.Any;
        _workOrder = workOrder;
        _records = await WorkOrderRecords.LoadAsync(Bus, _flags, workOrder, currentUser);
    }

    /// <summary>A new draft by <paramref name="currentUser"/> (numbered <paramref name="number"/> when given), or the saved work order.</summary>
    private async Task<WorkOrder> FindOrCreateWorkOrderAsync(EditMode mode, string? number, Employee currentUser)
    {
        if (mode != EditMode.New)
        {
            return (await Bus.Send(new WorkOrderByNumberQuery(number!)))!;
        }

        var workOrder = WorkOrderBuilder.CreateNewWorkOrder(currentUser);
        if (!string.IsNullOrEmpty(number))
        {
            workOrder.Number = number;
        }
        return workOrder;
    }

    private async Task ReloadAttachmentsAsync() =>
        _records = _records with { Attachments = await WorkOrderRecords.LoadAttachmentsAsync(Bus, _flags, _workOrder!.Id) };

    private async Task HandleSubmit()
    {
        if (_isSubmitting)
        {
            return;
        }

        try
        {
            _isSubmitting = true;
            await SubmitAsync();
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    private async Task SubmitAsync()
    {
        var currentUser = _currentUser!;
        var workOrder = await FindOrCreateWorkOrderAsync(Model.Mode, Model.WorkOrderNumber, currentUser);
        var assignee = Model.AssignedToUserName == null
            ? null
            : await Bus.Send(new EmployeeByUserNameQuery(Model.AssignedToUserName));
        Model.ApplyTo(workOrder, assignee);
        _experiment.LogConversion(workOrder, SelectedCommand);
        await SendIfReady(CommandFor(workOrder, currentUser));
    }

    /// <summary>The selected command; a save records the room and due date it replaces, a shelve carries its reason.</summary>
    private IStateCommand? CommandFor(WorkOrder workOrder, Employee currentUser)
    {
        var command = CommandWithShelveReason(SaveDraftCommand.WithPreviousRoomNumber(
            _stateCommands.GetMatchingCommand(workOrder, currentUser, SelectedCommand!),
            Model.OriginalRoomNumber));
        return command is SaveDraftCommand saveDraft ? saveDraft with { PreviousDueDate = Model.OriginalDueDate } : command;
    }

    private IStateCommand? CommandWithShelveReason(IStateCommand command)
    {
        if (command is not InProgressToAssignedCommand shelve)
        {
            return command;
        }

        return ShelvedCommand(shelve);
    }

    private InProgressToAssignedCommand? ShelvedCommand(InProgressToAssignedCommand shelve)
    {
        var reason = Model.ShelveReason?.Trim() ?? "";
        var error = WorkOrderReasonRule.Validate(reason);
        if (error != null)
        {
            _shelveReasonError = error;
            return null;
        }

        _shelveReasonError = null;
        return shelve with { Reason = reason };
    }

    private async Task SendIfReady(IStateCommand? command)
    {
        if (command == null)
        {
            return;
        }

        var result = await Bus.Send(command);
        EventBus.Notify(new WorkOrderChangedEvent(result));
        NavigationManager.NavigateTo("/workorder/search");
    }

    private WorkOrderReadAloud ReadAloud => new(TranslationService, SpeechSynthesis, Logger);

    private Task SpeakTitleAsync() => SpeakIfEnabledAsync(Model.Title);

    private Task SpeakDescriptionAsync() => SpeakIfEnabledAsync(Model.Description);

    private Task SpeakIfEnabledAsync(string? text) =>
        _flags.SpeechReadAloud ? ReadAloud.SpeakAsync(text, _preferredLanguage) : Task.CompletedTask;

    private Task DictateTitleAsync() => _dictation?.ToggleAsync(DictationTarget.Title, _preferredLanguage) ?? Task.CompletedTask;

    private Task DictateDescriptionAsync() =>
        _dictation?.ToggleAsync(DictationTarget.Description, _preferredLanguage) ?? Task.CompletedTask;

    private const int DuplicateCheckDelayMilliseconds = 600;

    /// <summary>Pre-fills the form from an intake draft and re-runs the possible-duplicate check.</summary>
    private void ApplyIntakeDraft(WorkOrderIntakeDraft draft)
    {
        Model.ApplyIntake(draft, UserOptions.Select(o => o.Value));
        _ = SchedulePossibleDuplicateCheckAsync();
    }

    private Task HandleTitleEditedAsync() => SchedulePossibleDuplicateCheckAsync();

    /// <summary>
    /// Debounced possible-duplicate check: waits for title edits to settle, then asks for open
    /// work orders with the same title. Advisory only — never blocks saving and never fails the form.
    /// </summary>
    private async Task SchedulePossibleDuplicateCheckAsync()
    {
        CancelPendingDuplicateCheck();
        if (!CanCheckPossibleDuplicates ||
            (Model.Title?.Trim().Length ?? 0) < WorkOrderTitleRule.MinimumTitleLength)
        {
            _possibleDuplicates = [];
            return;
        }

        var cancellation = new CancellationTokenSource();
        _duplicateCheck = cancellation;
        try
        {
            await Task.Delay(DuplicateCheckDelayMilliseconds, cancellation.Token);
            var matches = await Bus.Send(new PossibleDuplicateWorkOrdersQuery(
                Model.Title ?? string.Empty, Model.RoomNumber, _workOrder?.Id ?? Guid.Empty));
            if (cancellation.IsCancellationRequested)
            {
                return;
            }

            _possibleDuplicates = matches;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogWarning(ex, "Possible-duplicate check failed; the warning stays hidden.");
            _possibleDuplicates = [];
        }

        await InvokeAsync(StateHasChanged);
    }

    private void CancelPendingDuplicateCheck()
    {
        _duplicateCheck?.Cancel();
        _duplicateCheck?.Dispose();
        _duplicateCheck = null;
    }

    private void AppendDictation(DictationTarget target, string transcript)
    {
        if (target == DictationTarget.Title)
        {
            Model.Title = AppendTranscript(Model.Title, transcript);
        }
        else if (target == DictationTarget.Description)
        {
            Model.Description = AppendTranscript(Model.Description, transcript);
        }
    }

    private static string AppendTranscript(string? existingText, string transcript)
    {
        return string.IsNullOrEmpty(existingText) ? transcript : $"{existingText} {transcript}";
    }

    private string DictateButtonClass(DictationTarget target)
    {
        return _dictation?.IsListeningTo(target) == true
            ? "btn-app btn-app--danger btn-app--icon"
            : "btn-app btn-app--secondary btn-app--icon";
    }

    private string DictateAriaPressed(DictationTarget target)
    {
        return _dictation?.IsListeningTo(target) == true ? "true" : "false";
    }

    public async ValueTask DisposeAsync()
    {
        CancelPendingDuplicateCheck();
        if (_dictation != null)
        {
            await _dictation.DisposeAsync();
        }
    }
}

public record WorkOrderChangedEvent(StateCommandResult Result) : IUiBusEvent;
