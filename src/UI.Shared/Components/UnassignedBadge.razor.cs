using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;

namespace ClearMeasure.Bootcamp.UI.Shared.Components;

/// <summary>
/// NavMenu badge with the live count of Draft (unassigned) work orders. Polls
/// <see cref="UnassignedCountQuery"/> on a timer (default 60 seconds), also refreshes when a work
/// order changes or the user navigates, and stays hidden while nothing is unassigned. Clicking it
/// opens the work order list filtered by Draft status.
/// </summary>
public partial class UnassignedBadge
{
    [Inject] private NavigationManager Navigation { get; set; } = null!;

    /// <summary>How often the count is re-read from the server. Defaults to 60 seconds.</summary>
    [Parameter]
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(60);

    private Timer? _timer;
    private int _count;

    internal int Count => _count;

    internal string FilteredHref =>
        $"workorder/search?Status={WorkOrderStatus.Draft.Key}";

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        await LoadAsync();
        if (RefreshInterval > TimeSpan.Zero)
        {
            _timer = new Timer(_ => _ = InvokeAsync(LoadAsync), null, RefreshInterval, RefreshInterval);
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var response = await Bus.Send(new UnassignedCountQuery());
            _count = response.Count;
        }
        catch (Exception ex)
        {
            // The badge is best-effort: keep the last known count (or hidden) rather than breaking the nav.
            Logger.LogWarning(ex, "Unassigned count refresh failed; badge keeps its last known count.");
        }

        StateHasChanged();
    }

    public void Handle(WorkOrderChangedEvent theEvent) => _ = InvokeAsync(LoadAsync);

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = InvokeAsync(LoadAsync);

    public enum Elements
    {
        UnassignedBadge
    }

    public override void Dispose()
    {
        _timer?.Dispose();
        Navigation.LocationChanged -= OnLocationChanged;
        base.Dispose();
    }
}