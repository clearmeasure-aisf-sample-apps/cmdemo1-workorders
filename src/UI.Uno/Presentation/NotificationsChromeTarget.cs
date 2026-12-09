using ClearMeasure.Bootcamp.UI.Uno.Services;
using Microsoft.UI.Xaml.Controls;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>UI targets updated when notifications load in the shell top bar.</summary>
public sealed record NotificationsChromeTarget(TextBlock Badge, StackPanel Container, AppRouter Router);
