using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ClearMeasure.Bootcamp.UI.Shared.Components;

/// <summary>
/// Conditionally renders <see cref="ChildContent"/> when <see cref="Enabled"/> is true, or optional
/// <see cref="DisabledContent"/> when false, keeping parent Razor templates flat.
/// </summary>
public sealed class FeatureGate : ComponentBase
{
    /// <summary>Whether the gated UI section is enabled.</summary>
    [Parameter] public bool Enabled { get; set; }

    /// <summary>Content rendered when <see cref="Enabled"/> is true.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Optional fallback content rendered when <see cref="Enabled"/> is false.</summary>
    [Parameter] public RenderFragment? DisabledContent { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) =>
        RenderFragmentIfPresent(builder, Enabled ? ChildContent : DisabledContent);

    private static void RenderFragmentIfPresent(RenderTreeBuilder builder, RenderFragment? fragment)
    {
        if (fragment is not null)
        {
            builder.AddContent(0, fragment);
        }
    }
}
