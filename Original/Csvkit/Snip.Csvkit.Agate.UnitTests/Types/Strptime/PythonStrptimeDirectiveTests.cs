using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Strptime;

namespace Snip.Csvkit.Agate.UnitTests.Types.Strptime;

/// <summary>
/// Pins <c>datetime.datetime.strptime</c> for each directive CPython 3.14's <c>Lib/_strptime.py</c>
/// supports in the C locale: the expressions of <c>TimeRE.__init__</c> (lines 354-424) and the
/// group handling of <c>_strptime</c> (lines 586-712), shown as <c>str(datetime)</c>.
/// </summary>
[TestClass]
public sealed class PythonStrptimeDirectiveTests
{
    [TestMethod]
    [DataRow("5", "%d", "1900-01-05 00:00:00", DisplayName = "%d, line 356 and 619")]
    [DataRow(" 5", "%d", "1900-01-05 00:00:00", DisplayName = "%d with a leading space, line 356 ' [1-9]'")]
    [DataRow("31", "%e", "1900-01-31 00:00:00", DisplayName = "%e is %d, line 409")]
    [DataRow("12:00:00.5", "%H:%M:%S.%f", "1900-01-01 12:00:00.500000", DisplayName = "%f padded to microseconds, lines 646-650")]
    [DataRow("123456", "%f", "1900-01-01 00:00:00.123456", DisplayName = "%f of six digits, line 357")]
    [DataRow("7", "%k", "1900-01-01 07:00:00", DisplayName = "%k is the H group, line 359")]
    [DataRow("23", "%H", "1900-01-01 23:00:00", DisplayName = "%H, line 358 and 621")]
    [DataRow("12", "%I", "1900-01-01 00:00:00", DisplayName = "%I without %p is AM, 12 is midnight, lines 627-631")]
    [DataRow("3", "%l", "1900-01-01 03:00:00", DisplayName = "%l is the I group, line 361")]
    [DataRow("12 AM", "%I %p", "1900-01-01 00:00:00", DisplayName = "%I %p: 12 AM is hour 0, lines 627-631")]
    [DataRow("11 am", "%I %p", "1900-01-01 11:00:00", DisplayName = "%I %p: AM keeps the hour, line 627")]
    [DataRow("12 PM", "%I %p", "1900-01-01 12:00:00", DisplayName = "%I %p: 12 PM is noon, lines 632-637")]
    [DataRow("1 pm", "%I %P", "1900-01-01 13:00:00", DisplayName = "%P is %p, PM adds 12, line 410 and 636")]
    [DataRow("2024 060", "%Y %j", "2024-02-29 00:00:00", DisplayName = "%j, line 363 and 666")]
    [DataRow("1900 366", "%Y %j", "1901-01-01 00:00:00", DisplayName = "%j past the year's end, lines 767-771")]
    [DataRow("2024-03-04 05:06:07", "%Y-%m-%d %H:%M:%S", "2024-03-04 05:06:07", DisplayName = "%Y %m %d %H %M %S, lines 364-366")]
    [DataRow("68", "%y", "2068-01-01 00:00:00", DisplayName = "%y 68 is 2068, lines 602-605")]
    [DataRow("69", "%y", "1969-01-01 00:00:00", DisplayName = "%y 69 is 1969, lines 606-607")]
    [DataRow("Wednesday March 17 1999", "%A %B %d %Y", "1999-03-17 00:00:00", DisplayName = "%A %B, lines 374-376 and 615")]
    [DataRow("wed mar 17 1999", "%a %b %d %Y", "1999-03-17 00:00:00", DisplayName = "%a %b, lines 375-377 and 617")]
    [DataRow("SEPTEMBER", "%B", "1900-09-01 00:00:00", DisplayName = "%B ignores case, line 492 IGNORECASE")]
    [DataRow("2024 0 0", "%Y %U %w", "2023-12-31 00:00:00", DisplayName = "%U week 0 Sunday steps into the previous year, lines 495-513 and 757-760")]
    [DataRow("2024 1 1", "%Y %W %w", "2024-01-01 00:00:00", DisplayName = "%W week 1 Monday, lines 495-513")]
    [DataRow("2024 10 3", "%Y %W %u", "2024-03-06 00:00:00", DisplayName = "%W with %u, lines 659-661")]
    [DataRow("2024 10 Wed", "%Y %U %a", "2024-03-13 00:00:00", DisplayName = "%U on a year starting Monday, line 505")]
    [DataRow("2024 01 1", "%G %V %u", "2024-01-01 00:00:00", DisplayName = "%G %V %u, fromisocalendar, lines 752-756")]
    [DataRow("2020 53 1", "%G %V %u", "2020-12-28 00:00:00", DisplayName = "%V week 53 of a leap year starting Wednesday")]
    [DataRow("2015 53 Sunday", "%G %V %A", "2016-01-03 00:00:00", DisplayName = "%V week 53 of a year starting Thursday")]
    [DataRow("2024 01 0", "%G %V %w", "2024-01-07 00:00:00", DisplayName = "%w 0 is Sunday, lines 653-658")]
    [DataRow("5%", "%d%%", "1900-01-05 00:00:00", DisplayName = "%% is a percent sign, line 382")]
    [DataRow("Wed Mar 17 22:44:55 1999", "%c", "1999-03-17 22:44:55", DisplayName = "%c is the C locale's '%a %b %d %H:%M:%S %Y', line 424")]
    [DataRow("03/17/99", "%x", "1999-03-17 00:00:00", DisplayName = "%x is the C locale's '%m/%d/%y', line 423")]
    [DataRow("22:44:55", "%X", "1900-01-01 22:44:55", DisplayName = "%X is the C locale's '%H:%M:%S', line 422")]
    [DataRow("10:44:55 PM", "%r", "1900-01-01 22:44:55", DisplayName = "%r is the C locale's '%I:%M:%S %p', line 421")]
    [DataRow("22:44:55", "%T", "1900-01-01 22:44:55", DisplayName = "%T, line 419")]
    [DataRow("22:44", "%R", "1900-01-01 22:44:00", DisplayName = "%R, line 420")]
    [DataRow("", "%Od%Om%Ow%Oy%OC%OH%OI%OM%OS%Oe", "1900-01-01 00:00:00", DisplayName = "%O directives are '' in the C locale, lines 389-407 and 436-437")]
    [DataRow("2024", "%-Y", "2024-01-01 00:00:00", DisplayName = "flags are skipped, line 476")]
    [DataRow("2024", "%_4Y", "2024-01-01 00:00:00", DisplayName = "flag and width are skipped, line 476")]
    [DataRow("", "", "1900-01-01 00:00:00", DisplayName = "defaults 1900-01-01 midnight, lines 568-570 and 737-743")]
    [DataRow("\u0662\u0660\u0662\u0664", "%Y", "2024-01-01 00:00:00", DisplayName = "\\d and int() take any decimal digits, line 371 and 610")]
    [DataRow("2024 \t\u001c 03", "%Y %m", "2024-03-01 00:00:00", DisplayName = "whitespace runs are \\s+, str.isspace(), line 457")]
    [DataRow("2024 ", "%Y ", "2024-01-01 00:00:00", DisplayName = "trailing whitespace in the format, line 457")]
    [DataRow("o'clock 5", "o'clock %H", "1900-01-01 05:00:00", DisplayName = "an apostrophe, line 458")]
    [DataRow("o\u02bcclock 5", "o'clock %H", "1900-01-01 05:00:00", DisplayName = "an apostrophe matches U+02BC, line 458")]
    [DataRow("(2024).[x]{1}+?*^$|\\", "(%Y).[x]{1}+?*^$|\\", "2024-01-01 00:00:00", DisplayName = "regular expression characters are literal, line 456")]
    [DataRow("T12", "t%H", "1900-01-01 12:00:00", DisplayName = "literal text ignores case, line 492")]
    public void ParseDateTime_Directive_GivesPythonDatetime(string dataString, string format, string expected)
    {
        Assert.AreEqual(expected, PythonStrptime.ParseDateTime(dataString, format).ToString());
    }

    [TestMethod]
    [DataRow("+0530", "1900-01-01 00:00:00+05:30", DisplayName = "lines 690-706")]
    [DataRow("-05:30", "1900-01-01 00:00:00-05:30", DisplayName = "colon dropped, lines 693-694")]
    [DataRow("+05:30:15", "1900-01-01 00:00:00+05:30:15", DisplayName = "seconds, lines 695-702")]
    [DataRow("+053015", "1900-01-01 00:00:00+05:30:15", DisplayName = "seconds without colons, line 702")]
    [DataRow("+05:30:00.5", "1900-01-01 00:00:00+05:30:00.500000", DisplayName = "fraction padded, lines 704-706")]
    [DataRow("-00:00:00.5", "1900-01-01 00:00:00-00:00:00.500000", DisplayName = "negative fraction, lines 707-709")]
    [DataRow("Z", "1900-01-01 00:00:00+00:00", DisplayName = "Z is UTC, lines 689-690")]
    [DataRow("+2359", "1900-01-01 00:00:00+23:59", DisplayName = "just under a day, line 1446 of _datetimemodule.c")]
    public void ParseDateTime_UtcOffset_IsAware(string offset, string expected)
    {
        Assert.AreEqual(expected, PythonStrptime.ParseDateTime(offset, "%z").ToString());
    }

    [TestMethod]
    public void ParseDateTime_LowercaseZ_DoesNotMatch()
    {
        // (?-i:Z), line 372: the Z of UTC is case-sensitive.
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonStrptime.ParseDateTime("z", "%z"));
        Assert.AreEqual("time data 'z' does not match format '%z'", error.Message);
    }

    [TestMethod]
    public void Parse_Weekdays_TakeTheDirectiveOverTheDate()
    {
        // Lines 651-661: weekday comes from %A, %a, %w or %u and is not checked against the date.
        Assert.AreEqual(4, PythonStrptime.Parse("1999-03-17 Fri", "%Y-%m-%d %a").Weekday);
        Assert.AreEqual(6, PythonStrptime.Parse("0", "%w").Weekday);
        Assert.AreEqual(2, PythonStrptime.Parse("3", "%w").Weekday);
        Assert.AreEqual(6, PythonStrptime.Parse("7", "%u").Weekday);
        Assert.AreEqual(2, PythonStrptime.Parse("1999-03-17", "%Y-%m-%d").Weekday, "line 772: weekday from the date");
        Assert.AreEqual(76, PythonStrptime.Parse("1999-03-17", "%Y-%m-%d").Julian, "lines 762-766: julian from the date");
    }

    [TestMethod]
    public void Parse_LeapDayWithoutYear_ComputesIn1904AndReturns1900()
    {
        // Lines 738-741 and 774-777: February 29th without a year is computed in 1904, then 1900 is returned.
        StrptimeResult result = PythonStrptime.Parse("02-29", "%m-%d");
        Assert.AreEqual(new StrptimeResult(1900, 2, 29, 0, 0, 0, 0, 60, -1, null, null, 0, 0), result);
    }

    [TestMethod]
    public void Parse_LaterGroup_WinsOverEarlier()
    {
        // found_dict keeps the pattern's order, line 579: %y after %Y sets the year last.
        Assert.AreEqual(2001, PythonStrptime.Parse("1999 01", "%Y %y").Year);
    }

    [TestMethod]
    public void ParseDate_Text_GivesPythonDate()
    {
        // _strptime_datetime_date, lines 786-791.
        Assert.AreEqual("2024-02-29", PythonStrptime.ParseDate("2024-02-29", "%Y-%m-%d").ToString());
        PythonException error = Assert.ThrowsExactly<PythonException>(() => PythonStrptime.ParseDate("02-29", "%m-%d"));
        Assert.AreEqual("day 29 must be in range 1..28 for month 2 in year 1900", error.Message);
    }

    [TestMethod]
    public void ParseDateTime_RepeatedFormat_UsesTheCachedExpression()
    {
        // _regex_cache, lines 546-561: a second call with the same format gives the same answer.
        Assert.AreEqual("2024-01-01 00:00:00", PythonStrptime.ParseDateTime("2024", "%Y").ToString());
        Assert.AreEqual("2025-01-01 00:00:00", PythonStrptime.ParseDateTime("2025", "%Y").ToString());
    }

    [TestMethod]
    public void Parse_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PythonStrptime.Parse(null!, "%Y"));
        Assert.ThrowsExactly<ArgumentNullException>(() => PythonStrptime.Parse("2024", null!));
    }
}
