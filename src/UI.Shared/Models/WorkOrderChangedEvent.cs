using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.UI.Shared.Models;

/// <summary>Raised in the client UI after a work order state command succeeds.</summary>
public record WorkOrderChangedEvent(StateCommandResult Result);
