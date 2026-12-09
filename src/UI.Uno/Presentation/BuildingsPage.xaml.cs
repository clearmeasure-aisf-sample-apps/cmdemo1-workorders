using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Buildings &amp; Rooms facility overview page.</summary>
public sealed partial class BuildingsPage : UserControl
{
    private readonly BuildingsModel _model;
    private readonly IFeatureFlags _flags;
    private readonly AppRouter _router;

    /// <summary>Creates the Buildings &amp; Rooms page.</summary>
    public BuildingsPage(IServiceProvider services)
    {
        InitializeComponent();
        _model = new BuildingsModel(services.GetRequiredService<IBus>());
        _flags = services.GetRequiredService<IFeatureFlags>();
        _router = services.GetRequiredService<AppRouter>();
        BrowserInterop.SetTitle("Buildings & Rooms - .NET Conf Work Orders");
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!await _flags.IsEnabledAsync(FeatureFlagNames.BuildingManagement))
        {
            StatusText.Text = "Buildings & Rooms is unavailable.";
            AutomationProperties.SetAutomationId(StatusText, "buildings-unavailable");
            return;
        }

        var buildings = await _model.Buildings;
        if (buildings.Count == 0)
        {
            StatusText.Text = "No work orders found.";
            return;
        }

        StatusText.Visibility = Visibility.Collapsed;
        foreach (var building in buildings)
        {
            BuildingsPanel.Children.Add(BuildBuildingCard(building));
        }
    }

    private Border BuildBuildingCard(BuildingSummary building)
    {
        var label = string.IsNullOrEmpty(building.Building) ? "No building" : building.Building;
        var body = new StackPanel { Spacing = 8 };
        body.Children.Add(new TextBlock { Text = label, FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });

        foreach (var room in building.Rooms)
        {
            body.Children.Add(BuildRoomRow(building.Building, label, room));
        }

        var card = new Border
        {
            Padding = new Thickness(16),
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Child = body
        };
        AutomationProperties.SetAutomationId(card, $"building-card-{label}");
        return card;
    }

    private StackPanel BuildRoomRow(string? buildingKey, string buildingLabel, RoomSummary room)
    {
        var roomLabel = string.IsNullOrEmpty(room.Room) ? "No room" : room.Room;
        var buildingQuery = string.IsNullOrEmpty(buildingKey)
            ? "NoBuilding=true"
            : $"Building={Uri.EscapeDataString(buildingKey)}";
        var roomQuery = string.IsNullOrEmpty(room.Room)
            ? "NoRoom=true"
            : $"Room={Uri.EscapeDataString(room.Room)}";
        var prefix = $"{buildingQuery}&{roomQuery}";

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        AutomationProperties.SetAutomationId(row, $"room-item-{buildingLabel}-{roomLabel}");
        row.Children.Add(new TextBlock { Text = roomLabel, MinWidth = 140, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(CountLink($"{room.OpenCount} Open", $"room-open-link-{buildingLabel}-{roomLabel}", $"/workorder/search?{prefix}&OpenOnly=true"));
        row.Children.Add(CountLink($"{room.OverdueCount} Overdue", $"room-overdue-link-{buildingLabel}-{roomLabel}", $"/workorder/search?{prefix}&OverdueOnly=true"));
        row.Children.Add(CountLink($"{room.CompletedLast30Days} Completed 30d", $"room-completed-link-{buildingLabel}-{roomLabel}", $"/workorder/search?{prefix}&Status=Complete&CompletedWithinDays=30"));
        return row;
    }

    private HyperlinkButton CountLink(string text, string testId, string route)
    {
        var link = new HyperlinkButton { Content = text };
        AutomationProperties.SetAutomationId(link, testId);
        link.Click += (_, _) => _router.NavigateTo(route);
        return link;
    }
}
