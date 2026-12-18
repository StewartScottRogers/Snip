using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Locales;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Locales;

/// <summary>
/// Pins agate 1.14.2's <c>Number(locale=...)</c> (<c>number.py</c>, lines 38-52) over Babel 2.19.0's
/// <c>Locale.parse(locale).number_symbols['latn']</c>, each symbol cited from its CLDR 49 file
/// (<c>common/main/*.xml</c> of <c>cldr-common-49.zip</c>).
/// </summary>
[TestClass]
public sealed class AgateNumberLocaleTests
{
    /// <summary>
    /// <c>de_DE.xml</c> has no <c>symbols</c>, so <c>de.xml</c> lines 4668-4669 give <c>&lt;decimal&gt;,&lt;/decimal&gt;</c>
    /// and <c>&lt;group&gt;.&lt;/group&gt;</c>; <c>Number.cast</c> removes the group and reads the decimal as a point.
    /// </summary>
    [TestMethod]
    public void Cast_GermanGermany_ReadsDotGroupsAndCommaDecimal()
    {
        AgateNumber number = new(locale: "de_DE");

        object? value = number.Cast("1.234,5");

        Assert.AreEqual(".", number.GroupSymbol);
        Assert.AreEqual(",", number.DecimalSymbol);
        Assert.AreEqual("1234.5", value!.ToString());
    }

    /// <summary>
    /// <c>fr_FR.xml</c> has no <c>symbols</c>, so <c>fr.xml</c> lines 4810-4811 give <c>,</c> and the narrow no-break
    /// space U+202F as the group.
    /// </summary>
    [TestMethod]
    public void Cast_FrenchFrance_ReadsNarrowNoBreakSpaceGroups()
    {
        AgateNumber number = new(locale: "fr_FR");

        object? value = number.Cast("1\u202F234,5");

        Assert.AreEqual("\u202F", number.GroupSymbol);
        Assert.AreEqual(",", number.DecimalSymbol);
        Assert.AreEqual("1234.5", value!.ToString());
        Assert.ThrowsExactly<AgateCastException>(() => number.Cast("1 234,5"));
    }

    /// <summary><c>en_US.xml</c> has no <c>symbols</c>; <c>en.xml</c> lines 5403-5404 give <c>.</c> and <c>,</c>.</summary>
    [TestMethod]
    public void Cast_EnglishUnitedStates_ReadsCommaGroupsAndDotDecimal()
    {
        AgateNumber number = new(locale: "en_US");

        object? value = number.Cast("1,234.5");

        Assert.AreEqual(",", number.GroupSymbol);
        Assert.AreEqual(".", number.DecimalSymbol);
        Assert.AreEqual("1234.5", value!.ToString());
    }

    /// <summary>
    /// <c>Locale.parse('en_XX')</c> finds no data, neither as given nor through <c>likely_subtags['en']</c>
    /// (<c>en_Latn_US</c>, tried as <c>en_Latn_XX</c> and <c>en_XX</c>), and raises <c>UnknownLocaleError</c>
    /// (core.py, lines 135-140 and 456), even when both symbols are given (number.py, line 38).
    /// </summary>
    [TestMethod]
    public void Constructor_UnknownLocale_RaisesUnknownLocaleError()
    {
        BabelUnknownLocaleException error = Assert.ThrowsExactly<BabelUnknownLocaleException>(() => new AgateNumber(locale: "en_XX"));
        Assert.ThrowsExactly<BabelUnknownLocaleException>(() => new AgateNumber(locale: "en_XX", groupSymbol: ",", decimalSymbol: "."));

        Assert.AreEqual("babel.core.UnknownLocaleError", error.TypeName);
        Assert.AreEqual("unknown locale 'en_XX'", error.Message);
        Assert.AreEqual("en_XX", error.Identifier);
    }

    /// <summary><c>parse_locale</c> refuses a language with anything but letters (core.py, line 1349).</summary>
    [TestMethod]
    public void NumberSymbolsOf_MalformedLocale_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateNumberLocale.NumberSymbolsOf("de-DE"));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("expected only letters, got 'de-de'", error.Message);
    }

    /// <summary>The symbols of further locales, each cited from its CLDR 49 file.</summary>
    /// <param name="locale">The <c>-L</c> locale.</param>
    /// <param name="group">The group symbol.</param>
    /// <param name="decimalSymbol">The decimal symbol.</param>
    [TestMethod]
    [DataRow("de_CH", "'", ".", DisplayName = "de_CH.xml lines 223-224")]
    [DataRow("de_AT", ".", ",", DisplayName = "de_AT.xml line 107's group is draft, so de.xml's")]
    [DataRow("en_ZA", "\u00A0", ",", DisplayName = "en_ZA.xml lines 242-244; line 245's alt group is skipped")]
    [DataRow("en_AU", ",", ".", DisplayName = "en_AU inherits en_001 (parentLocales), which inherits en.xml")]
    [DataRow("sr_Latn_RS", ".", ",", DisplayName = "sr_Latn.xml, which inherits root (nonlikelyScript)")]
    [DataRow("root", ",", ".", DisplayName = "root.xml lines 3076-3077")]
    public void NumberSymbolsOf_Locale_ReadsCldrSymbols(string locale, string group, string decimalSymbol)
    {
        BabelNumberSymbols symbols = AgateNumberLocale.NumberSymbolsOf(locale);

        Assert.AreEqual(new BabelNumberSymbols(group, decimalSymbol), symbols);
    }
}
