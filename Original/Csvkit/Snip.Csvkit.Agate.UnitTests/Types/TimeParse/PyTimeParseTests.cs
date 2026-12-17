using System.Globalization;
using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.TimeParse;

namespace Snip.Csvkit.Agate.UnitTests.Types.TimeParse;

/// <summary>
/// Pins pytimeparse 1.1.10's <c>parse</c> (<c>pytimeparse/timeparse.py</c>, <c>timeparse</c>), each expected value
/// taken from the line of timeparse.py its test names.
/// </summary>
[TestClass]
public sealed class PyTimeParseTests
{
    /// <summary>
    /// The docstring's examples, timeparse.py lines 135 to 159, and the formats of <c>TIMEFORMATS</c> (lines 56 to
    /// 76) whose fields are all digits, summed as an <c>int</c> by lines 176 to 183.
    /// </summary>
    [TestMethod]
    [DataRow("1:24", "84")] // line 135, MINCLOCK
    [DataRow(":22", "22")] // line 137, SECCLOCK
    [DataRow("1 minute, 24 secs", "84")] // line 139, OPTSEP's SEPARATORS
    [DataRow("1m24s", "84")] // line 141
    [DataRow("- 1 minute", "-60")] // line 150, COMPILED_SIGN
    [DataRow("+ 1 minute", "60")] // line 152
    [DataRow("1:30", "90")] // line 158
    [DataRow("1:24:30", "5070")] // line 48, HOURCLOCK
    [DataRow("32m", "1920")] // line 43, MINS
    [DataRow("1h", "3600")] // line 42, HOURS
    [DataRow("4 days 5 hours", "363600")] // lines 41 and 42
    [DataRow("5hr34m56s", "20096")] // lines 42 to 44
    [DataRow("1w 2d 3h 4m 5s", "788645")] // lines 40 to 44, MULTIPLIERS lines 87 to 91
    [DataRow("2 wks 1 dy", "1296000")] // lines 40 and 41
    [DataRow("1h/30m", "5400")] // line 45, SEPARATORS
    [DataRow("3 days 4:05:06", "273906")] // line 67, DAYS before HOURCLOCK
    [DataRow("1:02:03:04", "93784")] // line 50, DAYCLOCK
    [DataRow("1-02:03:04", "93784")] // line 50, DAYCLOCK's [:-]
    [DataRow("  -  1:24 \n", "-84")] // lines 78 and 80, the \s* around sign and format
    [DataRow("-0s", "0")] // line 177, sign * 0 is int 0
    [DataRow("1 HOUR 2 Minutes", "3720")] // line 80, re.I
    public void Parse_AllFieldsDigits_ReturnsInt(string text, string expected)
    {
        AssertInteger(expected, PyTimeParse.Parse(text));
    }

    /// <summary>
    /// Lines 185 to 204: when only the seconds are digits or absent, the other fields are summed in
    /// <c>Decimal</c> and truncated by <c>int()</c>, so the result is still an <c>int</c>.
    /// </summary>
    [TestMethod]
    [DataRow("1.2 minutes", "72")] // line 143
    [DataRow("4.1m", "246")] // lines 192 and 193: not 245 from float error
    [DataRow("1.0h", "3600")] // line 197
    [DataRow("1.5m 10s", "100")] // line 203, int(mdict["secs"], 10)
    [DataRow("-1.5h", "-5400")] // line 191, sign * (...)
    [DataRow("0.5.m", null)] // line 214, Decimal('0.5.') raises InvalidOperation
    [DataRow(".h", null)] // line 214, Decimal('.') raises InvalidOperation
    public void Parse_FractionalFieldsIntegerSeconds_ReturnsTruncatedInt(string text, string? expected)
    {
        AssertInteger(expected, PyTimeParse.Parse(text));
    }

    /// <summary>
    /// Line 197 multiplies and sums in the default decimal context, 28 digits rounded half to even: thirty nines
    /// after the point round up to a whole hour, where exact arithmetic gives 3599 seconds.
    /// </summary>
    [TestMethod]
    public void Parse_DecimalPastTwentyEightDigits_RoundsBeforeTruncating()
    {
        AssertInteger("3600", PyTimeParse.Parse("0." + new string('9', 30) + "h"));
        AssertInteger("4" + new string('0', 32), PyTimeParse.Parse(new string('1', 30) + ".5h"));
    }

    /// <summary>Line 197: a product past the context's <c>Emax</c> raises <c>decimal.Overflow</c>, which line 214 does not catch.</summary>
    [TestMethod]
    public void Parse_DecimalPastEmax_RaisesOverflow()
    {
        PythonException exception = Assert.ThrowsExactly<PythonException>(() => PyTimeParse.Parse(new string('1', 1_000_001) + ".5h"));

        Assert.AreEqual("decimal.Overflow", exception.TypeName);
        Assert.AreEqual("[<class 'decimal.Overflow'>]", exception.Message);
    }

    /// <summary>
    /// Lines 179 and 203: <c>int(v, 10)</c> raises <c>ValueError</c> for more than CPython 3.14's 4300 digits,
    /// which line 214 catches, so no format matches.
    /// </summary>
    [TestMethod]
    public void Parse_IntegerPastMaxStrDigits_ReturnsNone()
    {
        AssertInteger(new string('1', 4300), PyTimeParse.Parse(new string('1', 4300) + "s"));
        Assert.IsNull(PyTimeParse.Parse(new string('1', 4301) + "s"));
        Assert.IsNull(PyTimeParse.Parse("1.5h " + new string('1', 4301) + "s"));
    }

    /// <summary>Lines 205 to 213: when the seconds are fractional, every field is a <c>float</c>.</summary>
    [TestMethod]
    [DataRow("1.2 seconds", 1.2)] // line 145
    [DataRow("1:24.5", 84.5)] // line 47, MINCLOCK's fraction
    [DataRow(":22.5", 22.5)] // line 46, SECCLOCK's fraction
    [DataRow("1.5h 30.5s", 5430.5)] // line 209
    [DataRow("5.s", 5.0)] // line 209, float('5.')
    [DataRow(".5s", 0.5)] // line 209, float('.5')
    [DataRow("- 2.5s", -2.5)] // line 207, sign * sum
    [DataRow("0.5m 100.5s", 130.5)] // line 207, a later field larger than the sum so far
    public void Parse_FractionalSeconds_ReturnsFloat(string text, double expected)
    {
        AssertFloat(expected, PyTimeParse.Parse(text));
    }

    /// <summary>Line 207: <c>-1 * 0.0</c> is <c>-0.0</c>.</summary>
    [TestMethod]
    public void Parse_NegativeZeroSeconds_ReturnsNegativeZeroFloat()
    {
        PyTimeParseSeconds? seconds = PyTimeParse.Parse("-0.0s");

        AssertFloat(0.0, seconds);
        Assert.IsTrue(double.IsNegative(seconds!.Float));
    }

    /// <summary>
    /// Line 207's <c>sum()</c> is compensated in CPython 3.14: 9007200000000000 + 0.75 + 0.75 is
    /// 9007200000000002, where adding left to right keeps 9007200000000000; and an infinite field stays infinite.
    /// </summary>
    [TestMethod]
    public void Parse_FloatFields_SumsAsCPythonSumDoes()
    {
        AssertFloat(9007200000000002.0, PyTimeParse.Parse("104250000000d 0.0125m 0.75s"));
        AssertFloat(double.PositiveInfinity, PyTimeParse.Parse(new string('9', 400) + "d 0.5s"));
        AssertFloat(double.NegativeInfinity, PyTimeParse.Parse("-" + new string('9', 400) + "d 0.5s"));
    }

    /// <summary>Lines 209 and 214: <c>float('1.2.3')</c> raises <c>ValueError</c>, so no format matches.</summary>
    [TestMethod]
    public void Parse_MalformedFloat_ReturnsNone()
    {
        Assert.IsNull(PyTimeParse.Parse("1.2.3s"));
        Assert.IsNull(PyTimeParse.Parse("1h .s"));
    }

    /// <summary>
    /// Line 218: text no format matches is None; so is text whose match is only whitespace (line 170).
    /// </summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("-")]
    [DataRow("+")]
    [DataRow("abc")]
    [DataRow("1 hour later")]
    [DataRow("100:24")]
    [DataRow("--1h")]
    [DataRow("1y")]
    [DataRow("1:2")]
    public void Parse_UnmatchedText_ReturnsNone(string text)
    {
        Assert.IsNull(PyTimeParse.Parse(text));
    }

    /// <summary>
    /// Line 80's <c>re.I</c> and the Unicode <c>\d</c> and <c>\s</c>: U+212A matches <c>k</c>, U+017F <c>s</c>,
    /// U+0130 and U+0131 <c>i</c>; Arabic-Indic and astral digits read by value; U+001C is whitespace.
    /// </summary>
    [TestMethod]
    [DataRow("1 wee\u212A", "604800")]
    [DataRow("5 \u017Fec\u017F", "5")]
    [DataRow("1 m\u0131n", "60")]
    [DataRow("1 M\u0130N", "60")]
    [DataRow("\u0661\u0662m", "720")]
    [DataRow("\U0001D7D0h", "7200")]
    [DataRow("1h\u001C2m", "3720")]
    public void Parse_UnicodeText_MatchesAsPythonRe(string text, string expected)
    {
        AssertInteger(expected, PyTimeParse.Parse(text));
    }

    /// <summary>Parse refuses a null string.</summary>
    [TestMethod]
    public void Parse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PyTimeParse.Parse(null!));
    }

    private static void AssertInteger(string? expected, PyTimeParseSeconds? seconds)
    {
        if (expected is null)
        {
            Assert.IsNull(seconds);
            return;
        }

        Assert.IsNotNull(seconds);
        Assert.IsTrue(seconds.IsInteger);
        Assert.AreEqual(BigInteger.Parse(expected, CultureInfo.InvariantCulture), seconds.Integer);
    }

    private static void AssertFloat(double expected, PyTimeParseSeconds? seconds)
    {
        Assert.IsNotNull(seconds);
        Assert.IsFalse(seconds.IsInteger);
        Assert.AreEqual(expected, seconds.Float);
    }
}
