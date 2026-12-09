using System.Collections.Immutable;
using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using Uno.Extensions.Reactive;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>MVUX presentation model for the Buildings &amp; Rooms page.</summary>
public partial record BuildingsModel(IBus Bus)
{
    /// <summary>Reactive list of building and room work-order summaries.</summary>
    public IListFeed<BuildingSummary> Buildings => ListFeed.Async(async ct =>
        (await Bus.Send(new BuildingRoomSummaryQuery())).ToImmutableList());
}
