using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>
/// agate 1.14.2's <c>utils.max_precision</c> and <c>make_number_formatter</c> (agate/utils.py lines 119-166) and
/// Babel 2.17.0's <c>format_decimal</c> (babel/numbers.py lines 525-580 and 1377-1592) in <c>en_US</c>.
/// </summary>
[TestClass]
public sealed class AgateNumberFormatTests
{
    [TestMethod]
    [DataRow(new[] { "1.50", "2" }, 1L, DisplayName = "normalize() drops trailing zeros")]
    [DataRow(new[] { "100" }, 0L, DisplayName = "A whole number has no places")]
    [DataRow(new[] { "0.000" }, 0L, DisplayName = "Zero normalizes to exponent 0")]
    [DataRow(new[] { "NaN", "Infinity", "0.5" }, 1L, DisplayName = "NaN and infinities are skipped")]
    [DataRow(new[] { "1234567890123456789012345", "0.0001" }, 3L, DisplayName = "Whole and decimal places are cut to 28 together (utils.py lines 145-148)")]
    [DataRow(new[] { "1E+30" }, -3L, DisplayName = "The cut can go below zero")]
    public void MaxPrecision_Values_CountsTheMostPlaces(string[] values, long expected)
    {
        long places = AgateNumberFormat.MaxPrecision([.. values.Select(PythonDecimal.Parse), null]);

        Assert.AreEqual(expected, places);
    }

    [TestMethod]
    [DataRow("1234567.891", 2L, "", "1,234,567.89", DisplayName = "Groups of three, rounded")]
    [DataRow("0.125", 2L, "", "0.12", DisplayName = "Half to even, down")]
    [DataRow("0.135", 2L, "", "0.14", DisplayName = "Half to even, up")]
    [DataRow("0.1351", 2L, "", "0.14", DisplayName = "Above half rounds up")]
    [DataRow("0.1349", 2L, "", "0.13", DisplayName = "Below half rounds down")]
    [DataRow("1E-40", 2L, "", "0.00", DisplayName = "Far below the quantum rounds to zero")]
    [DataRow("-2.5", 0L, "\u2026", "-2\u2026", DisplayName = "No places, the sign and the ellipsis")]
    [DataRow("5E+2", 1L, "", "500.0", DisplayName = "A positive exponent is scaled up")]
    [DataRow("0E+50", 1L, "", "0.0", DisplayName = "Zero with a huge exponent")]
    [DataRow("NaN", 2L, "", "NaN.00", DisplayName = "NaN gets the places from b or '0'")]
    [DataRow("-NaN12", 0L, "", "--Na,N12", DisplayName = "A signed NaN is grouped like digits")]
    public void FormatDecimal_Value_WritesBabelsText(string value, long places, string suffix, string expected)
    {
        string text = AgateNumberFormat.FormatDecimal(PythonDecimal.Parse(value), places, suffix);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void FormatDecimal_Infinity_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => AgateNumberFormat.FormatDecimal(PythonDecimal.Parse("Infinity"), 2, string.Empty));
    }

    [TestMethod]
    public void FormatDecimal_MoreThan28Digits_RaisesInvalidOperation()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateNumberFormat.FormatDecimal(PythonDecimal.Parse("1E+30"), 0, string.Empty));

        Assert.AreEqual("decimal.InvalidOperation", error.TypeName);
    }

    [TestMethod]
    public void FormatDecimal_NegativePlaces_RaisesIndexError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateNumberFormat.FormatDecimal(PythonDecimal.Parse("1"), -1, string.Empty));

        Assert.AreEqual("IndexError", error.TypeName);
        Assert.AreEqual("string index out of range", error.Message);
    }
}
