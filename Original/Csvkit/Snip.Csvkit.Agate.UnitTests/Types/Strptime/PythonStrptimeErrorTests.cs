using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Strptime;

namespace Snip.Csvkit.Agate.UnitTests.Types.Strptime;

/// <summary>
/// Pins the exceptions <c>datetime.datetime.strptime</c> raises in CPython 3.14: those of
/// <c>Lib/_strptime.py</c>, of <c>re</c> compiling its pattern, and of the <c>datetime</c>
/// constructors in <c>Modules/_datetimemodule.c</c>.
/// </summary>
[TestClass]
public sealed class PythonStrptimeErrorTests
{
    [TestMethod]
    [DataRow("abc", "%Y", "time data 'abc' does not match format '%Y'", DisplayName = "no match, lines 563-565")]
    [DataRow("it's", "%Y", "time data \"it's\" does not match format '%Y'", DisplayName = "no match quotes with repr, line 564")]
    [DataRow("2024x", "%Y", "unconverted data remains: x", DisplayName = "unconverted data, lines 566-568")]
    [DataRow("61", "%M", "unconverted data remains: 1", DisplayName = "%M takes one digit when two exceed 59, line 365")]
    [DataRow("x", "%Q", "'Q' is a bad directive in format '%Q'", DisplayName = "bad directive, lines 555-557")]
    [DataRow("x", "%.", "'.' is a bad directive in format '%.'", DisplayName = "bad directive loses one backslash, line 555")]
    [DataRow("x", "%\U0001F600", "'\U0001F600' is a bad directive in format '%\U0001F600'", DisplayName = "a directive is one code point, line 476")]
    [DataRow("x", "%EY", "'EY' is a bad directive in format '%EY'", DisplayName = "%E is not supported, line 476")]
    [DataRow("x", "%C", "'C' is a bad directive in format '%C'", DisplayName = "%C has no expression, lines 354-382")]
    [DataRow("x", "%", "stray % in format '%'", DisplayName = "stray percent at the end, lines 552-554")]
    [DataRow("x", "% d", "stray % in format '% d'", DisplayName = "stray percent before whitespace, lines 552-554")]
    [DataRow("2024 060", "%G %j", "Day of the year directive '%j' is not compatible with ISO year directive '%G'. Use '%Y' instead.", DisplayName = "lines 717-720")]
    [DataRow("2024", "%G", "ISO year directive '%G' must be used with the ISO week directive '%V' and a weekday directive ('%A', '%a', '%w', or '%u').", DisplayName = "%G alone, lines 721-724")]
    [DataRow("2024 01", "%G %V", "ISO year directive '%G' must be used with the ISO week directive '%V' and a weekday directive ('%A', '%a', '%w', or '%u').", DisplayName = "%G %V without a weekday, lines 721-724")]
    [DataRow("01 1", "%V %u", "ISO week directive '%V' must be used with the ISO year directive '%G' and a weekday directive ('%A', '%a', '%w', or '%u').", DisplayName = "%V without a year, lines 726-729")]
    [DataRow("2024 01", "%Y %V", "ISO week directive '%V' must be used with the ISO year directive '%G' and a weekday directive ('%A', '%a', '%w', or '%u').", DisplayName = "%V without a weekday, lines 726-729")]
    [DataRow("2024 01 1", "%Y %V %u", "ISO week directive '%V' is incompatible with the year directive '%Y'. Use the ISO year '%G' instead.", DisplayName = "%V with %Y, lines 730-733")]
    [DataRow("2024 53 1", "%G %V %u", "Invalid week: 53", DisplayName = "week 53 of a year starting Monday, iso_to_ymd")]
    [DataRow("2014 53 1", "%G %V %u", "Invalid week: 53", DisplayName = "week 53 of a common year starting Wednesday, iso_to_ymd")]
    [DataRow("2024 0 1", "%G %V %u", "Invalid week: 0", DisplayName = "week 0, iso_to_ymd")]
    [DataRow("0000 01 1", "%G %V %u", "year must be in 1..9999, not 0", DisplayName = "ISO year 0, iso_to_ymd -4")]
    [DataRow("9999 52 7", "%G %V %u", "year must be in 1..9999, not 10000", DisplayName = "ISO date past 9999-12-31")]
    [DataRow("9999 366", "%Y %j", "year must be in 1..9999, not 10000", DisplayName = "fromordinal past 9999-12-31, line 767")]
    [DataRow("0001 0 0", "%Y %U %w", "year must be in 1..9999, not 0", DisplayName = "week 0 of year 1 steps into year 0, lines 757-760")]
    [DataRow("0000", "%Y", "year must be in 1..9999, not 0", DisplayName = "year 0, check_date_args")]
    [DataRow("1999-02-30", "%Y-%m-%d", "day 30 must be in range 1..28 for month 2 in year 1999", DisplayName = "out-of-range day, check_date_args")]
    [DataRow("02-29", "%m-%d", "day 29 must be in range 1..28 for month 2 in year 1900", DisplayName = "leap day without a year, lines 738-741 and 774-777")]
    [DataRow("61", "%S", "second must be in 0..59, not 61", DisplayName = "leap second, check_time_args")]
    [DataRow("+0530:00", "%z", "invalid literal for int() with base 10: ':0'", DisplayName = "second colon without the first, line 702 int(z[5:7])")]
    [DataRow("+05:3000", "%z", "Inconsistent use of : in +05:3000", DisplayName = "lines 696-699")]
    [DataRow("+99:00", "%z", "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not datetime.timedelta(days=4, seconds=10800)", DisplayName = "offset of a day or more, new_timezone")]
    [DataRow("-99:00", "%z", "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not datetime.timedelta(days=-5, seconds=75600)", DisplayName = "negative offset, delta_repr normalises")]
    [DataRow("+2400", "%z", "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not datetime.timedelta(days=1)", DisplayName = "exactly a day")]
    [DataRow("-24:00:00.000001", "%z", "offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not datetime.timedelta(days=-2, seconds=86399, microseconds=999999)", DisplayName = "microseconds in delta_repr")]
    public void ParseDateTime_BadInput_RaisesValueError(string dataString, string format, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonStrptime.ParseDateTime(dataString, format));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow("%d %d", "redefinition of group name 'd' as group 2; was group 1 at position 48", DisplayName = "re/_parser.py lines 94 and 851")]
    [DataRow("%H %k", "redefinition of group name 'H' as group 2; was group 1 at position 35", DisplayName = "%k is the H group")]
    [DataRow("%z %z", "redefinition of group name 'z' as group 4; was group 1 at position 63", DisplayName = "%z's own groups count")]
    [DataRow("\U0001F600%d %d", "redefinition of group name 'd' as group 2; was group 1 at position 49", DisplayName = "position in code points")]
    public void ParseDateTime_GroupTwice_RaisesPatternError(string format, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonStrptime.ParseDateTime("1 1", format));

        Assert.AreEqual("re.PatternError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
