using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Application-wide AI assistant chat page.</summary>
public sealed partial class ApplicationChatPage : UserControl
{
    private readonly IBus _bus;
    private readonly IUserSession _userSession;
    private readonly IFeatureFlags _flags;
    private readonly List<(bool IsUser, string Content)> _messages = [];
    private bool _loading;

    /// <summary>Creates the AI assistant chat page.</summary>
    public ApplicationChatPage(IServiceProvider services)
    {
        InitializeComponent();
        _bus = services.GetRequiredService<IBus>();
        _userSession = services.GetRequiredService<IUserSession>();
        _flags = services.GetRequiredService<IFeatureFlags>();
        BrowserInterop.SetTitle("AI Agent - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!await _flags.IsEnabledAsync(FeatureFlagNames.AiAssistant))
        {
            ChatCard.Visibility = Visibility.Collapsed;
            UnavailableText.Visibility = Visibility.Visible;
        }
    }

    private void OnInputKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            _ = SendAsync();
        }
    }

    private void OnSendClick(object sender, RoutedEventArgs e) => _ = SendAsync();

    private async Task SendAsync()
    {
        var prompt = ChatInputBox.Text?.Trim();
        if (_loading || string.IsNullOrWhiteSpace(prompt)) return;

        ChatInputBox.Text = "";
        AppendMessage(isUser: true, prompt);
        _loading = true;
        LoadingText.Visibility = Visibility.Visible;

        try
        {
            var userName = await _userSession.GetCurrentUserNameAsync() ?? "anonymous";
            var history = System.Linq.Enumerable.SkipLast(_messages, 1)
                .Select(m => new ChatHistoryMessage(m.IsUser ? "user" : "assistant", m.Content))
                .ToList();
            var response = await _bus.Send(new ApplicationChatQuery(prompt, userName) { ChatHistory = history });
            AppendMessage(isUser: false, string.IsNullOrWhiteSpace(response.Text) ? "No response received." : response.Text);
        }
        catch (Exception ex)
        {
            AppendMessage(isUser: false, $"Error: {ex.Message}");
        }
        finally
        {
            _loading = false;
            LoadingText.Visibility = Visibility.Collapsed;
        }
    }

    private void AppendMessage(bool isUser, string content)
    {
        var index = _messages.Count;
        _messages.Add((isUser, content));
        PlaceholderText.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Visible;

        var prefix = isUser ? nameof(ApplicationChat.Elements.UserMessage) : nameof(ApplicationChat.Elements.AiMessage);
        var block = new TextBlock { Text = content, TextWrapping = TextWrapping.Wrap };
        var bubble = new Border
        {
            Padding = new Thickness(12, 8, 12, 8),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Child = block
        };
        AutomationProperties.SetAutomationId(bubble, $"{prefix}{index}");
        HistoryPanel.Children.Add(bubble);
    }
}
