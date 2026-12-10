using Microsoft.AspNetCore.Components;

namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>Print layout: copyright year follows the injected clock, see <see cref="CopyrightNotice"/>.</summary>
public partial class PrintLayout
{
    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    /// <summary>Year shown in the print copyright line.</summary>
    private int CopyrightYear => CopyrightNotice.Year(Clock);
}
