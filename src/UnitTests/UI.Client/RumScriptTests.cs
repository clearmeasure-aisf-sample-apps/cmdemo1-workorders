using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.UI.Client;

[TestFixture]
public class RumScriptTests
{
    private string _markup = string.Empty;
    private string _script = string.Empty;

    [SetUp]
    public void SetUp()
    {
        var wwwroot = Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "UI", "Client", "wwwroot"));

        _markup = File.ReadAllText(Path.Combine(wwwroot, "index.html"));
        _script = File.ReadAllText(Path.Combine(wwwroot, "js", "rum.js"));
    }

    [Test]
    public void IndexHtml_RumScript_ShouldBeReferencedAfterChatScript()
    {
        _markup.IndexOf("js/chat.js", StringComparison.Ordinal).ShouldBeGreaterThan(-1);
        _markup.IndexOf("js/rum.js", StringComparison.Ordinal).ShouldBeGreaterThan(_markup.IndexOf("js/chat.js", StringComparison.Ordinal));
    }

    [TestCase("sendBeacon")]
    [TestCase("/_rum")]
    public void RumScript_RequiredContent_ShouldBePresent(string content)
    {
        _script.ShouldContain(content);
    }

    [TestCase("fetch(")]
    [TestCase("XMLHttpRequest")]
    public void RumScript_ForbiddenContent_ShouldBeAbsent(string content)
    {
        _script.ShouldNotContain(content);
    }

    [TestCase("Route")]
    [TestCase("TtfbMs")]
    [TestCase("DomContentLoadedMs")]
    [TestCase("LoadMs")]
    [TestCase("LcpMs")]
    [TestCase("Cls")]
    public void RumScript_BodyPropertyName_ShouldBePresent(string propertyName)
    {
        _script.ShouldContain(propertyName);
    }
}
