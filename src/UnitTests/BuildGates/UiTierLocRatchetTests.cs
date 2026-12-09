using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.BuildGates;

/// <summary>
/// Ratchet verifying the Uno Platform UI tier (<c>src/UI.Shared</c> + <c>src/UI.Uno</c>) stays well below
/// the retired Blazor WebAssembly UI tier (15,486 cloc code lines) and no Blazor client project returns.
/// </summary>
[TestFixture]
public class UiTierLocRatchetTests
{
    private const int MaxUiTierNonBlankLines = 7_500;

    [Test]
    public void ShouldKeepUiTierSmallerThanRetiredBlazorTier_WhenRepositoryIsScanned()
    {
        var checkout = RepositoryCheckout.Current;
        Directory.Exists(checkout.PathOf("src/UI/Client")).ShouldBeFalse("Blazor UI.Client must stay retired.");
        checkout.SourceFiles(".razor")
            .Where(path => checkout.Relative(path).StartsWith("src/UI.Shared/", StringComparison.OrdinalIgnoreCase))
            .ShouldBeEmpty("UI.Shared must contain no Razor components.");

        var uiFiles = checkout.SourceFiles(".cs", ".xaml", ".js", ".css")
            .Where(path => IsUiTierPath(checkout.Relative(path)))
            .ToArray();
        var nonBlankLines = uiFiles.Sum(path => File.ReadLines(path).Count(line => !string.IsNullOrWhiteSpace(line)));

        nonBlankLines.ShouldBeLessThanOrEqualTo(MaxUiTierNonBlankLines);
    }

    private static bool IsUiTierPath(string relativePath) =>
        relativePath.StartsWith("src/UI.Shared/", StringComparison.OrdinalIgnoreCase)
        || relativePath.StartsWith("src/UI.Uno/", StringComparison.OrdinalIgnoreCase);
}
