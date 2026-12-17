using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;

namespace Snip.Csvkit.Agate.UnitTests.Types.IsoDate;

/// <summary>Pins isodate 0.7.2's <c>parse_date</c> and <c>build_date_regexps</c> (<c>isodates.py</c> lines 23-193).</summary>
[TestClass]
public sealed class IsoDatesTests
{
    /// <summary>
    /// Reduced accuracy: a week is its Monday (lines 170-180), a month, year or century its first day
    /// (lines 164-167, 183-191), and month <c>00</c> becomes <c>defaultmonth</c> (line 191's <c>or</c>).
    /// Basic <c>YYYYMM</c> is a month, as the ordinal pattern needs three digits (lines 77-81, 104-107).
    /// </summary>
    /// <param name="text">The ISO 8601 date.</param>
    /// <param name="expected">The <c>isoformat()</c> of the result.</param>
    [TestMethod]
    [DataRow("2020-W10", "2020-03-02")]
    [DataRow("2021W01", "2021-01-04")]
    [DataRow("2020-03", "2020-03-01")]
    [DataRow("202003", "2020-03-01")]
    [DataRow("2020", "2020-01-01")]
    [DataRow("20", "2001-01-01")]
    [DataRow("2020-00-05", "2020-01-05")]
    public void ParseDate_ReducedAccuracy_TakesTheFirstDay(string text, string expected)
    {
        Assert.AreEqual(expected, IsoDates.ParseDate(text).IsoFormat());
    }

    /// <summary>Lines 35-36 and 41-44: other year digits, or <c>expanded</c>, require a sign.</summary>
    [TestMethod]
    public void ParseDate_ExpandedYear_TakesTheSign()
    {
        Assert.AreEqual("2020-03-04", IsoDates.ParseDate("+002020-03-04", 6).IsoFormat());
        Assert.AreEqual("2001-01-01", IsoDates.ParseDate("+0020", 6).IsoFormat());
        Assert.AreEqual("2020-03-04", IsoDates.ParseDate("+2020-03-04", expanded: true).IsoFormat());
        Assert.ThrowsExactly<Iso8601Error>(() => IsoDates.ParseDate("2020-03-04", expanded: true));
        Assert.AreEqual("year must be in 1..9999, not -2020", Assert.ThrowsExactly<PythonException>(() => IsoDates.ParseDate("-002020-03-04", 6)).Message);
        Assert.AreEqual("year must be in 1..9999, not 123456", Assert.ThrowsExactly<PythonException>(() => IsoDates.ParseDate("+123456", 6)).Message);
    }

    /// <summary><c>defaultmonth</c> and <c>defaultday</c> fill the parts a reduced date leaves out (lines 184, 186-191).</summary>
    [TestMethod]
    public void ParseDate_Defaults_FillMissingParts()
    {
        Assert.AreEqual("2020-06-15", IsoDates.ParseDate("2020", defaultmonth: 6, defaultday: 15).IsoFormat());
        Assert.AreEqual("2020-03-15", IsoDates.ParseDate("2020-03", defaultday: 15).IsoFormat());
        Assert.AreEqual("month must be in 1..12, not 0", Assert.ThrowsExactly<PythonException>(() => IsoDates.ParseDate("2020-00-05", defaultmonth: 0)).Message);
    }

    /// <summary>
    /// <c>date()</c> refuses year 0 and day 0 (<c>_datetimemodule.c</c> lines 650-666), and week or
    /// ordinal arithmetic past years 1 to 9999 raises <c>OverflowError</c> (line 816).
    /// </summary>
    /// <param name="text">The ISO 8601 date.</param>
    /// <param name="typeName">The Python exception type.</param>
    /// <param name="message">Its message.</param>
    [TestMethod]
    [DataRow("0000-01-01", "ValueError", "year must be in 1..9999, not 0")]
    [DataRow("0000-001", "ValueError", "year must be in 1..9999, not 0")]
    [DataRow("2020-03-00", "ValueError", "day 0 must be in range 1..31 for month 3 in year 2020")]
    [DataRow("0001-000", "OverflowError", "date value out of range")]
    [DataRow("9999-999", "OverflowError", "date value out of range")]
    public void ParseDate_OutOfRange_Raises(string text, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => IsoDates.ParseDate(text));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary>Year digits are limited to 3 to 9, where Python's patterns and C ints stay valid.</summary>
    /// <param name="yeardigits">The year digits.</param>
    [TestMethod]
    [DataRow(2)]
    [DataRow(10)]
    public void ParseDate_YearDigitsOutsideThreeToNine_Throws(int yeardigits)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => IsoDates.ParseDate("2020", yeardigits));
    }
}
