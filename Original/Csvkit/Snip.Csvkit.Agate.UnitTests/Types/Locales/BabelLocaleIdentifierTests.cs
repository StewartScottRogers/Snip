using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Locales;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>Pins Babel 2.19.0's <c>parse_locale</c> (<c>babel/core.py</c>, lines 1283-1381), mostly from its docstring.</summary>
[TestClass]
public sealed class BabelLocaleIdentifierTests
{
    /// <summary>Identifiers <c>parse_locale</c> splits, as <c>repr</c> of the tuple with <c>None</c> for a missing part.</summary>
    /// <param name="identifier">The identifier.</param>
    /// <param name="expected">The parts, joined with <c>|</c>, <c>-</c> for <c>None</c>.</param>
    [TestMethod]
    [DataRow("zh_CN", "zh|CN|-|-|-")]
    [DataRow("zh_Hans_CN", "zh|CN|Hans|-|-")]
    [DataRow("ca_es_valencia", "ca|ES|-|VALENCIA|-")]
    [DataRow("en_150", "en|150|-|-|-")]
    [DataRow("en_us_posix", "en|US|-|POSIX|-")]
    [DataRow("it_IT@euro", "it|IT|-|-|euro")]
    [DataRow("it_IT@", "it|IT|-|-|-")]
    [DataRow("en_US.UTF-8", "en|US|-|-|-")]
    [DataRow("de_DE.iso885915@euro", "de|DE|-|-|euro")]
    [DataRow("de_1996", "de|-|-|1996|-")]
    [DataRow("de_DE_123x", "de|DE|-|123X|-")]
    [DataRow("LATN", "latn|-|-|-|-")]
    [DataRow("sr_LATN", "sr|-|Latn|-|-")]
    [DataRow("xx_a\u4E2Dbc", "xx|-|A\u4E2DBc|-|-")]
    [DataRow("xx_\u0661\u0662\u0663", "xx|\u0661\u0662\u0663|-|-|-")]
    [DataRow("xx_\U0001D7D9\U0001D7DA\U0001D7DB", "xx|\U0001D7D9\U0001D7DA\U0001D7DB|-|-|-")]
    [DataRow("xx_\U0001D400\U0001D401", "xx|\U0001D400\U0001D401|-|-|-")]
    public void ParseLocale_Identifier_SplitsParts(string identifier, string expected)
    {
        BabelLocaleParts parts = BabelLocaleIdentifier.ParseLocale(identifier);

        string actual = string.Join('|', new[] { parts.Language, parts.Territory, parts.Script, parts.Variant, parts.Modifier }.Select(part => part ?? "-"));
        Assert.AreEqual(expected, actual);
    }

    /// <summary>Identifiers <c>parse_locale</c> refuses with <c>ValueError</c>.</summary>
    /// <param name="identifier">The identifier.</param>
    /// <param name="message">The message.</param>
    [TestMethod]
    [DataRow("", "empty locale identifier", DisplayName = "line 1338")]
    [DataRow("not_a_LOCALE_String", "'not_a_LOCALE_String' is not a valid locale identifier", DisplayName = "docstring")]
    [DataRow("de_abcde_x", "'de_abcde_x' is not a valid locale identifier", DisplayName = "the variant is the last part popped")]
    [DataRow("de_DE_x.UTF-8@euro", "'de_DE_x' is not a valid locale identifier", DisplayName = "the identifier without encoding and modifier")]
    [DataRow("@euro", "expected only letters, got ''", DisplayName = "empty language")]
    [DataRow("EN-us", "expected only letters, got 'en-us'", DisplayName = "line 1349 with the lowered language")]
    [DataRow("de_12", "'de_12' is not a valid locale identifier", DisplayName = "two digits are no territory")]
    [DataRow("de_1a2", "'de_1a2' is not a valid locale identifier", DisplayName = "three characters but not digits")]
    public void ParseLocale_Malformed_RaisesValueError(string identifier, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocaleIdentifier.ParseLocale(identifier));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary><c>parse_locale(None)</c> raises as an empty identifier does.</summary>
    [TestMethod]
    public void ParseLocale_Null_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => BabelLocaleIdentifier.ParseLocale(null));

        Assert.AreEqual("empty locale identifier", error.Message);
    }

    /// <summary><c>str.isdigit</c> and <c>str.isalpha</c> are false for an empty string.</summary>
    [TestMethod]
    public void Predicates_Empty_AreFalse()
    {
        Assert.IsFalse(BabelLocaleIdentifier.IsDigit(string.Empty));
        Assert.IsFalse(BabelLocaleIdentifier.IsAlpha(string.Empty));
        Assert.IsTrue(BabelLocaleIdentifier.IsDigit("\u00B2"));
    }
}
