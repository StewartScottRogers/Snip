using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Csvstat.Formatting;

namespace Snip.Csvkit.Csvstat.UnitTests.Formatting;

/// <summary>
/// csvstat's <c>format_decimal</c> (<c>csvkit/utilities/csvstat.py</c> lines 366-367) over CPython 3.14's
/// <c>locale.format_string</c> (<c>Lib/locale.py</c> lines 121-253) in <c>en_US</c>.
/// </summary>
[TestClass]
public sealed class PythonLocaleFormatTests
{
    [TestMethod]
    [DataRow("1234567.891", "%.3f", false, "1,234,567.891", DisplayName = "Groups of three, then zeroes stripped")]
    [DataRow("-1234.5", "%.3f", false, "-1,234.5", DisplayName = "A sign stays before the groups")]
    [DataRow("1234.5", "%10.1f", false, "   1,234.5", DisplayName = "A separator takes one padding space")]
    [DataRow("1234.5", "%-10.1f", false, "1,234.5   ", DisplayName = "Left-justified: the space comes off the right")]
    [DataRow("1234", "%d", false, "1,234", DisplayName = "%d is grouped")]
    [DataRow("1234", "%10d", false, "     1,234", DisplayName = "%d padded: grouping counts the spaces into the groups")]
    [DataRow("1234", "%-10d", false, "1,234     ", DisplayName = "_group sets trailing spaces aside; _strip_padding takes one from the right")]
    [DataRow("1234", "%s", false, "1234", DisplayName = "%s is not localized")]
    [DataRow("1234", "%.3f", true, "1234", DisplayName = "-G: no grouping")]
    [DataRow("1E+400", "%10.1f", false, "inf", DisplayName = "No digits: -1 separators strips every space")]
    [DataRow("1", "x%s%%", false, "x1%", DisplayName = "%% stands for a percent sign")]
    [DataRow("5", "abc", false, "abc", DisplayName = "No conversion")]
    [DataRow("2.5", "%e", false, "2.500000e+", DisplayName = "rstrip('0') eats the exponent's zeroes")]
    [DataRow("100", "%.0f", false, "1", DisplayName = "rstrip('0') eats a whole number's zeroes")]
    public void FormatDecimal_Value_FormatsAsCsvstat(string value, string format, bool noGrouping, string expected)
    {
        Assert.AreEqual(expected, PythonLocaleFormat.FormatDecimal(PythonDecimal.Parse(value), format, noGrouping));
    }

    [TestMethod]
    [DataRow("%s %s", "IndexError", DisplayName = "A second conversion finds no value")]
    [DataRow("%*d", "TypeError", DisplayName = "* takes the Decimal as the width")]
    [DataRow("%a", "TypeError", DisplayName = "%a is not a conversion the pattern finds, so no argument is left for it")]
    public void FormatString_BadFormat_Raises(string format, string typeName)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonLocaleFormat.FormatString(format, PythonDecimal.Parse("5"), grouping: true));

        Assert.AreEqual(typeName, error.TypeName);
    }
}
