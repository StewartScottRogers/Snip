namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strptime/1</c> against jq-1.8.2 on Windows in Arizona: the strptime that binary links, jq's day of the week
/// recomputed for every result, and the unread text appended when it starts with a blank.
/// </summary>
[TestClass]
public sealed class JqStrptimeBuiltinTests
{
    [TestMethod]
    [DataRow("2015-03-05T23:51:47Z", "%Y-%m-%dT%H:%M:%SZ", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("10", "%H", "[1900,0,0,10,0,0,6,367]")]
    [DataRow("2015", "%Y", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("2015-03", "%Y-%m", "[2015,2,0,0,0,0,6,367]")]
    [DataRow("2015-03-05", "%F", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("Thu Mar  5 23:51:47 2015", "%c", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("Thu Mar 5 23:51:47 2015", "%c", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("Thursday March 5 2015", "%A %B %d %Y", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("thu mar 5 2015", "%a %b %d %Y", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("Thu, 05 Mar 2015 23:51:47 +0100", "%a, %d %b %Y %H:%M:%S %z", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("Thu", "%A", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("Thursday", "%a", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("Monday 2015-03-05", "%A %Y-%m-%d", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("September", "%h", "[1900,8,0,0,0,0,5,367]")]
    [DataRow("MARCH", "%B", "[1900,2,0,0,0,0,3,367]")]
    [DataRow("Mar 5", "%b %e", "[1900,2,5,0,0,0,1,367]")]
    [DataRow("1", "%e", "[1900,0,1,0,0,0,0,367]")]
    [DataRow("5", "%e", "[1900,0,5,0,0,0,4,367]")]
    [DataRow("05", "%Od", "[1900,0,5,0,0,0,4,367]")]
    [DataRow("1", "%m", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("1 3", "%e %m", "[1900,2,1,0,0,0,4,367]")]
    [DataRow("03-05", "%m-%d", "[1900,2,5,0,0,0,1,367]")]
    [DataRow("2015 05", "%Y %d", "[2015,0,5,0,0,0,1,367]")]
    [DataRow("2015-02-29", "%Y-%m-%d", "[2015,1,29,0,0,0,0,59]")]
    [DataRow("1900-02-29", "%Y-%m-%d", "[1900,1,29,0,0,0,3,59]")]
    [DataRow("2015-12-31", "%F", "[2015,11,31,0,0,0,4,364]")]
    [DataRow("0", "%Y", "[0,0,0,0,0,0,5,367]")]
    [DataRow("9999", "%Y", "[9999,0,0,0,0,0,4,367]")]
    [DataRow("2015", "%EY", "[2015,0,0,0,0,0,3,367]")]
    public void Invoke_DatesAndNames_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("15", "%y", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("69", "%y", "[1969,0,0,0,0,0,2,367]")]
    [DataRow("68", "%y", "[2068,0,0,0,0,0,6,367]")]
    [DataRow("99", "%y", "[1999,0,0,0,0,0,4,367]")]
    [DataRow("20", "%C", "[2000,0,0,0,0,0,5,367]")]
    [DataRow("20 15", "%C %y", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("15 20", "%y %C", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("03/05/15", "%D", "[2003,4,15,0,0,0,4,134]")]
    [DataRow("03/05/15", "%x", "[2003,4,15,0,0,0,4,134]")]
    [DataRow("03/05/15", "%m/%d/%y", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("15-03-05", "%y-%m-%d", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("15 064", "%y %j", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("20 064", "%C %j", "[2000,2,4,0,0,0,6,63]")]
    public void Invoke_TwoDigitYearsAndCenturies_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("064", "%j", "[1900,0,0,0,0,0,6,63]")]
    [DataRow("001", "%j", "[1900,0,0,0,0,0,6,0]")]
    [DataRow("2015 064", "%Y %j", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2016 060", "%Y %j", "[2016,1,29,0,0,0,1,59]")]
    [DataRow("2015 001", "%Y %j", "[2015,0,1,0,0,0,4,0]")]
    [DataRow("2015 365", "%Y %j", "[2015,11,31,0,0,0,4,364]")]
    [DataRow("2015 366", "%Y %j", "[2015,24,31,0,0,0,3,365]")]
    [DataRow("2016 366", "%Y %j", "[2016,11,31,0,0,0,6,365]")]
    [DataRow("2015 064 1", "%Y %j %w", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 09 4", "%Y %U %w", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 09 4", "%Y %W %w", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 09", "%Y %U", "[2015,2,1,0,0,0,0,59]")]
    [DataRow("2015 09", "%Y %W", "[2015,2,2,0,0,0,1,60]")]
    [DataRow("1 2015", "%U %Y", "[2015,0,4,0,0,0,0,3]")]
    [DataRow("1900 00", "%Y %U", "[1900,-1,0,0,0,0,3,-1]")]
    [DataRow("2015 00", "%Y %U", "[2015,-1,-3,0,0,0,4,-4]")]
    [DataRow("2015 00 1", "%Y %W %u", "[2015,-1,-2,0,0,0,5,-3]")]
    [DataRow("2015 53 6", "%Y %U %w", "[2015,25,8,0,0,0,4,373]")]
    [DataRow("2015 3", "%Y %u", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("2015 Thu", "%Y %a", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("5 Thu", "%U %a", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("4", "%w", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("7", "%u", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("09", "%U", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("10", "%V", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("2015", "%G", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("99999", "%G", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("1 2015", "%G %Y", "[2015,0,0,0,0,0,3,367]")]
    [DataRow("2015 64 4", "%Y %G %u", "[2015,0,0,0,0,0,3,367]")]
    public void Invoke_DaysAndWeeksOfTheYear_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("11 PM", "%I %p", "[1900,0,0,23,0,0,6,367]")]
    [DataRow("12 AM", "%I %p", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("12 PM", "%I %p", "[1900,0,0,12,0,0,6,367]")]
    [DataRow("12", "%I", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("PM 11", "%p %I", "[1900,0,0,11,0,0,6,367]")]
    [DataRow("pm 11", "%p %I", "[1900,0,0,11,0,0,6,367]")]
    [DataRow("PM 12", "%p %l", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("0 PM", "%H %p", "[1900,0,0,12,0,0,6,367]")]
    [DataRow("AM", "%p", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("PM", "%p", "[1900,0,0,12,0,0,6,367]")]
    [DataRow("11:51:47 PM", "%r", "[1900,0,0,23,51,47,6,367]")]
    [DataRow("10:20:30 am", "%r", "[1900,0,0,10,20,30,6,367]")]
    [DataRow("23:51:47", "%X", "[1900,0,0,23,51,47,6,367]")]
    [DataRow("23:51", "%R", "[1900,0,0,23,51,0,6,367]")]
    [DataRow("10", "%k", "[1900,0,0,10,0,0,6,367]")]
    [DataRow("10", "%l", "[1900,0,0,10,0,0,6,367]")]
    [DataRow("10", "%M", "[1900,0,0,0,10,0,6,367]")]
    [DataRow("60", "%S", "[1900,0,0,0,0,60,6,367]")]
    [DataRow("61", "%S", "[1900,0,0,0,0,61,6,367]")]
    public void Invoke_TimesOfDay_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("1425599507", "%s", "[2015,2,5,16,51,47,4,63]")]
    [DataRow("0", "%s", "[1969,11,31,17,0,0,3,364]")]
    [DataRow("2147483647", "%s", "[2038,0,18,20,14,7,1,17]")]
    [DataRow("23:51:47 GMT", "%T %Z", "[1900,0,0,23,51,47,6,367]")]
    [DataRow("23:51:47 MST", "%T %Z", "[1900,0,0,23,51,47,6,367]")]
    [DataRow("XYZ", "%Z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("Foo-1", "%Z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("Foo bar", "%Z", "[1900,0,0,0,0,0,6,367,\" bar\"]")]
    [DataRow("1", "%Z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("é", "%Z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("", "%Z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow(" x", "%Z", "[1900,0,0,0,0,0,6,367,\" x\"]")]
    [DataRow("+0100", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("-07:00", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("+01", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("+23", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("-2359", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("Z", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("z", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("GMT+1", "%z", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("+01|", "%z|", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("+0100|", "%z|", "[1900,0,0,0,0,0,6,367]")]
    public void Invoke_EpochSecondsAndZones_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("%", "%%", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("%a", "%%a", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("a b", "a%nb", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("a b", "a%tb", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("ab", "a%nb", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("1 2", "%m%n%d", "[1900,0,2,0,0,0,1,367]")]
    [DataRow("abc", "abc", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("x  y", "x y", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("xy", "x y", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("2015  03", "%Y %m", "[2015,2,0,0,0,0,6,367]")]
    [DataRow("2015-03-05", "%Y-%m-%d ", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015-03-05 junk", "%Y-%m-%d", "[2015,2,5,0,0,0,4,63,\" junk\"]")]
    [DataRow("2015-03-05\tjunk", "%Y-%m-%d", "[2015,2,5,0,0,0,4,63,\"\\tjunk\"]")]
    [DataRow("2015-03-05T23:51:47Z  x", "%Y-%m-%dT%H:%M:%SZ", "[2015,2,5,23,51,47,4,63,\"  x\"]")]
    [DataRow("Thu Mar 5 23:51:47 2015 x", "%c", "[2015,2,5,23,51,47,4,63,\" x\"]")]
    [DataRow("", "", "[1900,0,0,0,0,0,6,367]")]
    [DataRow("  ", "", "[1900,0,0,0,0,0,6,367,\"  \"]")]
    public void Invoke_LiteralsBlanksAndTheRest_MatchJq(string input, string format, string expected)
    {
        Assert.AreEqual(expected, Parse(input, format));
    }

    [TestMethod]
    [DataRow("  2015", "%Y")]
    [DataRow("2015x03", "%Y %m")]
    [DataRow(" 5", "%e")]
    [DataRow("13", "%m")]
    [DataRow("32", "%d")]
    [DataRow("24", "%H")]
    [DataRow("60", "%M")]
    [DataRow("62", "%S")]
    [DataRow("0", "%I")]
    [DataRow("13", "%I")]
    [DataRow("000", "%j")]
    [DataRow("367", "%j")]
    [DataRow("0", "%u")]
    [DataRow("7", "%w")]
    [DataRow("54", "%U")]
    [DataRow("54", "%V")]
    [DataRow("100", "%g")]
    [DataRow("100", "%C")]
    [DataRow("123456", "%Y")]
    [DataRow("-5", "%Y")]
    [DataRow("ABC", "abc")]
    [DataRow("x y", "xy")]
    [DataRow("x", "")]
    [DataRow("x", "%Q")]
    [DataRow("a", "%")]
    [DataRow("2015", "%E")]
    [DataRow("2015", "%Ex")]
    [DataRow("12/31/99", "%D")]
    [DataRow("Thurs", "%a")]
    [DataRow("tues", "%a")]
    [DataRow("Sept", "%b")]
    [DataRow("x", "%a")]
    [DataRow("x", "%b")]
    [DataRow("13 PM", "%H %p")]
    [DataRow("12 PM", "%H %p")]
    [DataRow("11 P", "%I %p")]
    [DataRow("AMx", "%p")]
    [DataRow("a.m.", "%p")]
    [DataRow("10:20", "%H:%M:%S")]
    [DataRow("10", "%H:")]
    [DataRow("-5", "%s")]
    [DataRow("1425599507x", "%s")]
    [DataRow("2147483648", "%s")]
    [DataRow("4294967296", "%s")]
    [DataRow("32536850399", "%s")]
    [DataRow("99999999999999", "%s")]
    [DataRow("-", "%Z")]
    [DataRow("-1", "%Z")]
    [DataRow("_x", "%Z")]
    [DataRow("+", "%Z")]
    [DataRow("Z|", "%Z|")]
    [DataRow("Foo-1x", "%Zx")]
    [DataRow("", "%z")]
    [DataRow(" ", "%z")]
    [DataRow("+1", "%z")]
    [DataRow("+a", "%z")]
    [DataRow("+01:0", "%z")]
    [DataRow("+015", "%z")]
    [DataRow("+24", "%z")]
    [DataRow("+2400", "%z")]
    [DataRow("+0060", "%z")]
    [DataRow("+23:60", "%z")]
    [DataRow("Foo|", "%z|")]
    [DataRow("A|", "%z|")]
    [DataRow("2015-03-05T23:51:47.123Z", "%Y-%m-%dT%H:%M:%S.%fZ")]
    public void Invoke_TextThatDoesNotMatch_RaisesJqsError(string input, string format)
    {
        Assert.AreEqual($": date \"{input}\" does not match format \"{format}\"", Parse(input, format));
    }

    [TestMethod]
    [DataRow("\"2015-03-05T23:51:47Z\"|strptime(1)", ": strptime/1 requires string inputs and arguments")]
    [DataRow("{}|strptime(\"%Y\")", ": strptime/1 requires string inputs and arguments")]
    [DataRow("\"x\"|strptime(\"%Y\",\"%m\")", ": date \"x\" does not match format \"%Y\"")]
    [DataRow("\"2015-03-05T23:51:47Z\"|strptime(\"%Y-%m-%dT%H:%M:%SZ\")|mktime", "1425599507")]
    public void Invoke_OtherInputs_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    public void Invoke_EpochSecondsUnderDaylightSavingTime_GiveLocalTime()
    {
        Assert.AreEqual("[1969,11,31,19,0,0,3,364]", DateProgramRunner.Run("\"0\"|strptime(\"%s\")", FixedClock.Eastern));
    }

    private static string Parse(string input, string format)
    {
        string program = $"{Json(input)}|strptime({Json(format)})";
        return DateProgramRunner.Run(program);
    }

    private static string Json(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\t", "\\t") + "\"";
}
