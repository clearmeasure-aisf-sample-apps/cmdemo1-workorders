using IndexPage = ClearMeasure.Bootcamp.UI.Shared.Pages.Index;

namespace ClearMeasure.Bootcamp.AcceptanceTests.App;

[TestFixture]
public class LandingPageTests : AppAcceptanceTestBase
{
    /// <summary>Signed-out landing assertions need an anonymous context.</summary>
    protected override bool UseStorageStateSignIn => false;

    [Test, Retry(2)]
    public async Task Should_ShowDashboardHeader_WithoutHero_WhenSignedOut()
    {

        var heading = Page.Locator($"h1[data-testid='{nameof(IndexPage.Elements.HomeHeadingTooltip)}']");
        await heading.WaitForAsync();

        var titleColor = await heading.EvaluateAsync<string>("element => window.getComputedStyle(element).color");
        titleColor.ShouldBe("rgb(15, 23, 42)");
        await Expect(Page.Locator(".church-hero, .church-illustration, .lovejoy-quote")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId(nameof(IndexPage.Elements.SignInPrompt))).ToBeVisibleAsync();
    }

    [Test, Retry(2)]
    public async Task Should_ShowHelpLine_DirectlyUnderTagline()
    {
        var tagline = Page.GetByTestId(nameof(IndexPage.Elements.HomeTagline));
        var helpLine = Page.GetByTestId(nameof(IndexPage.Elements.HomeHelpLine));

        await Expect(tagline).ToHaveTextAsync("Work orders, made simple.");
        await Expect(helpLine).ToHaveTextAsync("Need help? Ask your administrator.");
        var taglineBox = (await tagline.BoundingBoxAsync())!;
        var helpLineBox = (await helpLine.BoundingBoxAsync())!;
        helpLineBox.X.ShouldBe(taglineBox.X, 1);
        var gap = helpLineBox.Y - (taglineBox.Y + taglineBox.Height);
        gap.ShouldBeInRange(0, 16);
    }
}
