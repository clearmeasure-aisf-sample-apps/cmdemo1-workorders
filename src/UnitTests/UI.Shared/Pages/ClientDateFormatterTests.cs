using System.Globalization;
using ClearMeasure.Bootcamp.UI.Shared.Pages;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Shared.Pages;

[TestFixture]
public class ClientDateFormatterTests
{
    private static readonly DateOnly Due = new(2026, 10, 23);

    [Test]
    public void ShouldReturnNull_WhenDateIsMissing()
    {
        ClientDateFormatter.Format((DateOnly?)null).ShouldBeNull();
        ClientDateFormatter.Format((DateTime?)null).ShouldBeNull();
    }

    [Test]
    public void ShouldLeaveCulture_WhenBrowserLanguageIsBlank()
    {
        var before = CultureInfo.CurrentCulture;
        ClientDateFormatter.ApplyBrowserCulture("  ");
        CultureInfo.CurrentCulture.ShouldBe(before);
    }

    [Test]
    public void ShouldLeaveCulture_WhenBrowserLanguageIsUnknown()
    {
        var before = CultureInfo.CurrentCulture;
        ClientDateFormatter.ApplyBrowserCulture("!!!");
        CultureInfo.CurrentCulture.ShouldBe(before);
    }

    [Test]
    public void ShouldFormatEnGbShortDate_WhenBrowserLanguageIsEnGb()
    {
        using (new CultureScope("en-US"))
        {
            ClientDateFormatter.ApplyBrowserCulture("en-GB");
            ClientDateFormatter.Format(Due).ShouldBe("23/10/2026");
        }
    }

    [Test]
    public void ShouldFormatEnGbShortDate_WhenBrowserLanguageHasExtraSubtag()
    {
        using (new CultureScope("en-US"))
        {
            ClientDateFormatter.ApplyBrowserCulture("en-GB-x-private");
            ClientDateFormatter.Format(Due).ShouldBe("23/10/2026");
        }
    }

    [Test]
    public void ShouldFormatEnUsShortDate_WhenCultureIsEnUs()
    {
        using (new CultureScope("en-US"))
        {
            ClientDateFormatter.Format(Due).ShouldBe("10/23/2026");
        }
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
        private readonly CultureInfo _ui = CultureInfo.CurrentUICulture;
        private readonly CultureInfo? _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
        private readonly CultureInfo? _defaultUi = CultureInfo.DefaultThreadCurrentUICulture;

        public CultureScope(string name)
        {
            var culture = CultureInfo.GetCultureInfo(name);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _ui;
            CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
            CultureInfo.DefaultThreadCurrentUICulture = _defaultUi;
        }
    }
}
