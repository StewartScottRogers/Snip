using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins Babel 2.19.0's <c>get_locale_identifier</c> (<c>babel/core.py</c>, lines 1384-1410).</summary>
[TestClass]
public sealed class BabelLocalePartsTests
{
    /// <summary>The docstring's examples, and empty parts left out as <c>filter(None, ...)</c> leaves them.</summary>
    [TestMethod]
    public void ToString_Parts_JoinsAsGetLocaleIdentifier()
    {
        Assert.AreEqual("de_DE_1999@custom", new BabelLocaleParts("de", "DE", null, "1999", "custom").ToString());
        Assert.AreEqual("fi@custom", new BabelLocaleParts("fi", null, null, null, "custom").ToString());
        Assert.AreEqual("zh_Hant_TW", new BabelLocaleParts("zh", "TW", "Hant", null, string.Empty).ToString());
        Assert.AreEqual("de", new BabelLocaleParts("de", string.Empty, null, null, null).ToString());
    }
}
