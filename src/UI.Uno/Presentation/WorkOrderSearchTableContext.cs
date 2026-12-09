using ClearMeasure.Bootcamp.UI.Shared.Models;
using ClearMeasure.Bootcamp.UI.Uno.Services;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>Context passed to <see cref="WorkOrderSearchRenderer.RenderTable"/>.</summary>
public sealed record WorkOrderSearchTableContext(
    WorkOrderRowSelection Selection,
    WorkOrderSearchFlags Flags,
    AppRouter Router,
    Action OnSelectionChanged);
