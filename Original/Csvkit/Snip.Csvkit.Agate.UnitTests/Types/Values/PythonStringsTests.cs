using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>Pins CPython 3.14's <c>str.strip()</c>, <c>str.strip(chars)</c> and <c>str.lower()</c> (<c>Objects/unicodeobject.c</c>).</summary>
[TestClass]
public sealed class PythonStringsTests
{
    /// <summary><c>str.isspace</c> counts U+001C to U+001F, U+0085 and U+00A0 as whitespace.</summary>
    [TestMethod]
    [DataRow("  a b  ", "a b")]
    [DataRow("\u001c\u001f\t a \u00a0\u0085\u3000", "a")]
    [DataRow("   ", "")]
    [DataRow("\u0001a\u0001", "\u0001a\u0001")]
    [DataRow("", "")]
    public void Strip_Whitespace_RemovesPythonWhitespace(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.Strip(text));
    }

    /// <summary><c>str.strip(chars)</c> reads its argument as a set of code points, astral ones included.</summary>
    [TestMethod]
    [DataRow("%%12%", "%", "12")]
    [DataRow("$-5$", "$", "-5")]
    [DataRow("ab", "ab", "")]
    [DataRow("\U0001F600a\U0001F600", "\U0001F600", "a")]
    [DataRow("\uD800a\uD800", "x", "\uD800a\uD800")]
    public void Strip_Characters_RemovesThoseCodePoints(string text, string characters, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.Strip(text, characters));
    }

    /// <summary>
    /// <c>str.lower</c> uses full case mappings: U+0130 lowers to <c>i</c> and U+0307, and a capital sigma
    /// after a cased letter with none after it lowers to a final sigma (<c>handle_capital_sigma</c>).
    /// </summary>
    [TestMethod]
    [DataRow("N/A", "n/a")]
    [DataRow("\u0130", "i\u0307")]
    [DataRow("\u039F\u0394\u039F\u03A3", "\u03BF\u03B4\u03BF\u03C2")]
    [DataRow("\u03A3", "\u03C3")]
    [DataRow("\u03A3\u0391", "\u03C3\u03B1")]
    [DataRow("\u0391\u03A3\u0391", "\u03B1\u03C3\u03B1")]
    [DataRow("\u0391\u03A31", "\u03B1\u03C21")]
    [DataRow("1\u03A3", "1\u03C3")]
    public void Lower_Text_LowersAsPython(string text, string expected)
    {
        Assert.AreEqual(expected, PythonStrings.Lower(text));
    }
}
