using System.Globalization;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.Intake;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.LlmGateway;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Builds the AI intake box, work order chat, attachment list, and status history panels for <see cref="WorkOrderManagePage"/>.</summary>
public static class WorkOrderManagePanels
{
    /// <summary>Builds the AI natural-language intake box when the intake feature is available.</summary>
    public static async Task BuildIntakeBoxAsync(Border host, IBus bus, Action<WorkOrderIntakeDraft> onDraft)
    {
        if (!await bus.Send(new WorkOrderIntakeAvailableQuery())) return;

        host.Visibility = Visibility.Visible;
        var panel = new StackPanel { Spacing = 8 };
        AutomationProperties.SetAutomationId(panel, nameof(WorkOrderIntakeBox.Elements.IntakeBox));
        var input = new TextBox { PlaceholderText = "Describe the facility request in plain English..." };
        AutomationProperties.SetAutomationId(input, nameof(WorkOrderIntakeBox.Elements.IntakeInput));
        var status = new TextBlock { Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(status, nameof(WorkOrderIntakeBox.Elements.IntakeStatus));
        var btn = new Button { Content = "Fill form from text" };
        AutomationProperties.SetAutomationId(btn, nameof(WorkOrderIntakeBox.Elements.IntakeButton));
        btn.Click += async (_, _) => await RunIntakeAsync(input, status, bus, onDraft);

        panel.Children.Add(input);
        panel.Children.Add(btn);
        panel.Children.Add(status);
        host.Child = panel;
    }

    private static async Task RunIntakeAsync(TextBox input, TextBlock status, IBus bus, Action<WorkOrderIntakeDraft> onDraft)
    {
        if (string.IsNullOrWhiteSpace(input.Text)) return;
        status.Text = "Drafting...";
        status.Visibility = Visibility.Visible;
        var result = await bus.Send(new WorkOrderIntakeQuery(input.Text));
        if (result.Draft is not null)
        {
            onDraft(result.Draft);
            status.Text = "Draft applied.";
            return;
        }

        status.Text = "Could not parse intake text.";
    }

    /// <summary>Builds the per-work-order AI chat panel.</summary>
    public static Border BuildChatPanel(IBus bus, WorkOrder workOrder, string userName)
    {
        var history = new StackPanel { Spacing = 6 };
        AutomationProperties.SetAutomationId(history, nameof(WorkOrderChat.Elements.ChatHistory));
        var input = new TextBox { PlaceholderText = "Ask AI about this work order..." };
        AutomationProperties.SetAutomationId(input, nameof(WorkOrderChat.Elements.ChatInput));
        var send = new Button { Content = "Send" };
        AutomationProperties.SetAutomationId(send, nameof(WorkOrderChat.Elements.SendButton));
        var msgCount = 0;

        send.Click += async (_, _) =>
        {
            var prompt = input.Text?.Trim();
            if (string.IsNullOrWhiteSpace(prompt)) return;
            input.Text = "";
            AddChatBubble(history, prompt, $"{nameof(WorkOrderChat.Elements.UserMessage)}{msgCount++}");
            var response = await bus.Send(new ApplicationChatQuery($"Regarding WO-{workOrder.Number} ({workOrder.Title}): {prompt}", userName));
            AddChatBubble(history, response.Text ?? "No response.", $"{nameof(WorkOrderChat.Elements.AiMessage)}{msgCount++}");
        };

        var panel = new StackPanel { Spacing = 8, Padding = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = "Work Order AI Chat", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        panel.Children.Add(history);
        panel.Children.Add(input);
        panel.Children.Add(send);
        return new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = panel };
    }

    private static void AddChatBubble(StackPanel history, string text, string testId)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(block, testId);
        history.Children.Add(block);
    }

    /// <summary>Appends the attachments section to <paramref name="host"/>.</summary>
    public static async Task AddAttachmentsAsync(StackPanel host, IBus bus, WorkOrder workOrder, Employee currentUser)
    {
        var attachments = await bus.Send(new WorkOrderAttachmentsQuery(workOrder.Id));
        var section = new StackPanel { Spacing = 6 };
        AutomationProperties.SetAutomationId(section, nameof(WorkOrderManage.Elements.AttachmentsSection));
        section.Children.Add(new TextBlock { Text = $"Attachments ({attachments.Length})", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var canRemove = RemoveAttachmentCommand.CanRemove(workOrder, currentUser);

        foreach (var attachment in attachments)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            AutomationProperties.SetAutomationId(row, nameof(WorkOrderManage.Elements.AttachmentRow));
            var name = new TextBlock { Text = attachment.FileName };
            AutomationProperties.SetAutomationId(name, nameof(WorkOrderManage.Elements.AttachmentFileName));
            row.Children.Add(name);
            if (canRemove)
            {
                row.Children.Add(BuildRemoveButton(section, row, bus, new AttachmentRemoval(workOrder.Id, attachment.Id, currentUser.UserName)));
            }

            section.Children.Add(row);
        }

        host.Children.Add(section);
    }

    private sealed record AttachmentRemoval(Guid WorkOrderId, Guid AttachmentId, string UserName);

    private static Button BuildRemoveButton(StackPanel section, StackPanel row, IBus bus, AttachmentRemoval removal)
    {
        var remove = new Button { Content = "Remove" };
        AutomationProperties.SetAutomationId(remove, nameof(WorkOrderManage.Elements.AttachmentRemove));
        remove.Click += async (_, _) =>
        {
            await bus.Send(new RemoveAttachmentCommand(removal.WorkOrderId, removal.AttachmentId, removal.UserName));
            section.Children.Remove(row);
        };
        return remove;
    }

    /// <summary>Appends the status history table to <paramref name="host"/>.</summary>
    public static async Task AddStatusHistoryAsync(StackPanel host, IBus bus, Guid workOrderId)
    {
        var changes = await bus.Send(new WorkOrderStatusHistoryQuery(workOrderId));
        var section = new StackPanel { Spacing = 6 };
        AutomationProperties.SetAutomationId(section, nameof(WorkOrderManage.Elements.StatusHistory));
        section.Children.Add(new TextBlock { Text = "Status History", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });

        foreach (var change in changes)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            AutomationProperties.SetAutomationId(row, nameof(WorkOrderManage.Elements.StatusHistoryRow));
            row.Children.Add(Tagged(change.ChangedDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), nameof(WorkOrderManage.Elements.StatusHistoryDate)));
            row.Children.Add(Tagged(change.FromStatus.Display, nameof(WorkOrderManage.Elements.StatusHistoryFromStatus)));
            row.Children.Add(Tagged("→ " + change.ToStatus.Display, nameof(WorkOrderManage.Elements.StatusHistoryToStatus)));
            row.Children.Add(Tagged(change.ChangedBy?.DisplayName ?? "", nameof(WorkOrderManage.Elements.StatusHistoryChangedBy)));
            if (!string.IsNullOrWhiteSpace(change.Reason))
            {
                row.Children.Add(Tagged(change.Reason, nameof(WorkOrderManage.Elements.StatusHistoryReason)));
            }

            section.Children.Add(row);
        }

        host.Children.Add(section);
    }

    private static TextBlock Tagged(string text, string testId)
    {
        var block = new TextBlock { Text = text };
        AutomationProperties.SetAutomationId(block, testId);
        return block;
    }
}
