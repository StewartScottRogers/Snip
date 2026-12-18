using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Types.Values;

/// <summary>Pins agate 1.14.2's <c>Number.__init__</c> and <c>Number.cast</c> (<c>number.py</c>, lines 35-106) for <c>en_US</c>.</summary>
[TestClass]
public sealed class AgateNumberTests
{
    /// <summary>
    /// Line 77 strips; 82 strips <c>%</c>; 84-86 take one leading <c>-</c>; 90-91 strip each currency symbol;
    /// 93-94 remove the group symbol <c>,</c> and read <c>.</c>; 100 returns <c>Decimal(d) * sign</c>.
    /// </summary>
    [TestMethod]
    [DataRow("1,234.5", "1234.5")]
    [DataRow(" 1,234,567 ", "1234567")]
    [DataRow("$1,234.56", "1234.56")]
    [DataRow("-$5", "-5")]
    [DataRow("$-5", "-5")]
    [DataRow("--5", "5")]
    [DataRow("\u20AC1.5\u20AC", "1.5")]
    [DataRow("\u00A5\u00A30.25", "0.25")]
    [DataRow("12%", "12")]
    [DataRow("%-3%", "-3")]
    [DataRow("-0", "-0")]
    [DataRow("007", "7")]
    [DataRow("1e3", "1E+3")]
    [DataRow("1_000", "1000")]
    [DataRow(".5", "0.5")]
    [DataRow("Infinity", "Infinity")]
    [DataRow("-inf", "-Infinity")]
    [DataRow("-NaN", "NaN")]
    [DataRow("123456789012345678901234567895", "1.234567890123456789012345679E+29")]
    public void Cast_EnUsNumber_ReadsDecimal(string value, string expected)
    {
        Assert.AreEqual(expected, new AgateNumber().Cast(value)!.ToString());
    }

    /// <summary>Line 106: <c>'Can not parse value "%s" as Decimal.' % d</c>, with <c>d</c> as lines 77-94 left it.</summary>
    [TestMethod]
    [DataRow("abc", "abc")]
    [DataRow("-$abc%", "abc")]
    [DataRow("1.2.3", "1.2.3")]
    [DataRow("1,2.3.4", "12.3.4")]
    [DataRow("sNaN", "sNaN")]
    [DataRow("-", "")]
    [DataRow("\u00A3\u00A50.25", "\u00A50.25")]
    public void Cast_NotANumber_RaisesCastError(string value, string shown)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateNumber().Cast(value));

        Assert.AreEqual($"Can not parse value \"{shown}\" as Decimal.", error.Message);
        Assert.IsFalse(new AgateNumber().Test(value));
    }

    /// <summary>Lines 96-97: with <c>no_leading_zeroes</c>, a leading <c>0</c> not before the point is refused.</summary>
    [TestMethod]
    [DataRow("007", "007")]
    [DataRow("-01", "01")]
    public void Cast_NoLeadingZeroes_RefusesLeadingZero(string value, string shown)
    {
        AgateCastException error = Assert.ThrowsExactly<AgateCastException>(() => new AgateNumber(noLeadingZeroes: true).Cast(value));

        Assert.AreEqual($"Can not parse value \"{shown}\" as Decimal without leading zeroes", error.Message);
    }

    [TestMethod]
    [DataRow("0", "0")]
    [DataRow("0.5", "0.5")]
    [DataRow("10", "10")]
    public void Cast_NoLeadingZeroes_AcceptsZeroAndPoint(string value, string expected)
    {
        AgateNumber number = new(noLeadingZeroes: true);

        Assert.IsTrue(number.NoLeadingZeroes);
        Assert.AreEqual(expected, number.Cast(value)!.ToString());
    }

    /// <summary>Decimal's <c>Overflow</c> is not caught by <c>except (InvalidOperation, ValueError)</c> (line 102), so it escapes.</summary>
    [TestMethod]
    public void Cast_PastEmax_RaisesOverflow()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => new AgateNumber().Test("1E+1000000"));

        Assert.AreEqual("decimal.Overflow", error.TypeName);
    }

    [TestMethod]
    public void Cast_None_IsNone()
    {
        Assert.IsNull(new AgateNumber().Cast(null));
    }

    /// <summary>Lines 50-52: <c>group_symbol or ...</c>, so a given symbol wins and an empty one falls back to the locale's.</summary>
    [TestMethod]
    public void Constructor_Symbols_OverrideTheLocale()
    {
        AgateNumber european = new(groupSymbol: ".", decimalSymbol: ",");
        AgateNumber empty = new(groupSymbol: string.Empty, decimalSymbol: string.Empty);

        Assert.AreEqual("1234.5", european.Cast("1.234,5")!.ToString());
        Assert.AreEqual(",", empty.GroupSymbol);
        Assert.AreEqual(".", empty.DecimalSymbol);
    }

    [TestMethod]
    public void Constructor_CurrencySymbols_DefaultToAgatesList()
    {
        AgateNumber custom = new(currencySymbols: ["CHF"]);

        Assert.AreEqual(19, AgateNumber.DefaultCurrencySymbols.Count);
        CollectionAssert.AreEqual(AgateNumber.DefaultCurrencySymbols.ToArray(), new AgateNumber().CurrencySymbols.ToArray());
        Assert.AreEqual("12", custom.Cast("CHF12FC")!.ToString());
        Assert.ThrowsExactly<AgateCastException>(() => custom.Cast("$12"));
    }

    /// <summary>
    /// Lines 51-52: a given symbol wins over the locale's (<c>de_DE</c>'s are <c>.</c> and <c>,</c>), an empty one
    /// does not; the locale symbols themselves are pinned in <c>Types/Locales/AgateNumberLocaleTests</c>.
    /// </summary>
    [TestMethod]
    public void Constructor_GivenSymbols_OverrideLocale()
    {
        AgateNumber given = new(locale: "de_DE", groupSymbol: " ", decimalSymbol: ".");
        AgateNumber empty = new(locale: "de_DE", groupSymbol: string.Empty, decimalSymbol: string.Empty);

        Assert.AreEqual(" ", given.GroupSymbol);
        Assert.AreEqual(".", given.DecimalSymbol);
        Assert.AreEqual(".", empty.GroupSymbol);
        Assert.AreEqual(",", empty.DecimalSymbol);
    }
}
