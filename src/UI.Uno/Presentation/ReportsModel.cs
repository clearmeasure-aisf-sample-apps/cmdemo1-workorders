using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using Uno.Extensions.Reactive;

namespace ClearMeasure.Bootcamp.UI.Uno.Presentation;

/// <summary>MVUX presentation model for the Reports page.</summary>
public partial record ReportsModel(IBus Bus)
{
    /// <summary>Reactive feed loading aggregated work order metrics and trends.</summary>
    public IFeed<WorkOrderReportsData> Report => Feed.Async(async ct => await Bus.Send(new WorkOrderReportsQuery()));
}
