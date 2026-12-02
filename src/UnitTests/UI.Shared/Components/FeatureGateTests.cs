using Bunit;
using ClearMeasure.Bootcamp.UI.Shared.Components;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Components;

[TestFixture]
public class FeatureGateTests
{
    [Test]
    public void ShouldRenderChildContent_When_EnabledIsTrue()
    {
        using var ctx = new BunitContext();

        var component = ctx.Render<FeatureGate>(parameters => parameters
            .Add(gate => gate.Enabled, true)
            .AddChildContent("<span data-testid='enabled'>On</span>")
            .Add(gate => gate.DisabledContent, builder => builder.AddMarkupContent(0, "<span data-testid='disabled'>Off</span>")));

        component.Find("[data-testid='enabled']").TextContent.ShouldBe("On");
        component.FindAll("[data-testid='disabled']").ShouldBeEmpty();
    }

    [Test]
    public void ShouldRenderDisabledContent_When_EnabledIsFalse()
    {
        using var ctx = new BunitContext();

        var component = ctx.Render<FeatureGate>(parameters => parameters
            .Add(gate => gate.Enabled, false)
            .AddChildContent("<span data-testid='enabled'>On</span>")
            .Add(gate => gate.DisabledContent, builder => builder.AddMarkupContent(0, "<span data-testid='disabled'>Off</span>")));

        component.Find("[data-testid='disabled']").TextContent.ShouldBe("Off");
        component.FindAll("[data-testid='enabled']").ShouldBeEmpty();
    }

    [Test]
    public void ShouldRenderNothing_When_EnabledIsFalseAndNoDisabledContent()
    {
        using var ctx = new BunitContext();

        var component = ctx.Render<FeatureGate>(parameters => parameters
            .Add(gate => gate.Enabled, false)
            .AddChildContent("<span data-testid='enabled'>On</span>"));

        component.Markup.Trim().ShouldBeEmpty();
    }
}
