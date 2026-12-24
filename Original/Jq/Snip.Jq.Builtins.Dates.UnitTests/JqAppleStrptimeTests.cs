namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strptime/1</c> as jq-1.8.2's macOS build answers with <c>TZ=MST7</c>, measured on macOS 26 in the C locale (ADR-0211).
/// </summary>
[TestClass]
public sealed class JqAppleStrptimeTests
{
    private const string NoMatch = "no match";

    private static readonly TimeZoneInfo Mountain = TimeZoneInfo.CreateCustomTimeZone("MST7", TimeSpan.FromHours(-7), "MST7", "MST");

    [TestMethod]
    [DataRow("2015-03-05T23:51:47Z", "%Y-%m-%dT%H:%M:%SZ", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("03/05/15", "%D", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("03/05/15", "%x", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015-03-05", "%F", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015-13-05", "%F", NoMatch)]
    [DataRow("Thu Mar  5 23:53:41 2015", "%c", "[2015,2,5,23,53,41,4,63]")]
    [DataRow("Thu Mar  5 23:53:41 GMT 2015", "%+", "[2015,2,5,16,53,41,4,63]")]
    [DataRow("5", "%e", "[1900,0,5,0,0,0,4,4]")]
    [DataRow(" 5", "%d", "[1900,0,5,0,0,0,4,4]")]
    [DataRow("  5", "%d", NoMatch)]
    [DataRow("  5", "%e", "[1900,0,5,0,0,0,4,4]")]
    [DataRow("32", "%d", NoMatch)]
    [DataRow("5 rest", "%d", "[1900,0,5,0,0,0,4,4,\" rest\"]")]
    [DataRow("5rest", "%d", NoMatch)]
    public void Strptime_Dates_HaveBothDaysRecomputed(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("10:20", "%H:%M", "[1900,0,0,10,20,0,6,-1]")]
    [DataRow(" 10", "%H", NoMatch)]
    [DataRow("24", "%H", NoMatch)]
    [DataRow("10", "%k", "[1900,0,0,10,0,0,6,-1]")]
    [DataRow("10:", "%H:%M", "[1900,0,0,10,0,0,6,-1]")]
    [DataRow("10:x", "%H:%M", NoMatch)]
    [DataRow("60", "%S", "[1900,0,0,0,0,60,6,-1]")]
    [DataRow("61", "%S", NoMatch)]
    [DataRow("", "%S", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("23:53:41", "%T", "[1900,0,0,23,53,41,6,-1]")]
    [DataRow("23:53:41", "%X", "[1900,0,0,23,53,41,6,-1]")]
    [DataRow("23:53", "%R", "[1900,0,0,23,53,0,6,-1]")]
    [DataRow("11:53:41 PM", "%r", "[1900,0,0,23,53,41,6,-1]")]
    [DataRow("5 PM", "%I %p", "[1900,0,0,17,0,0,6,-1]")]
    [DataRow("12 am", "%l %p", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("PM 5", "%p %I", "[1900,0,0,5,0,0,6,-1]")]
    [DataRow("13 PM", "%H %p", NoMatch)]
    [DataRow("5 XM", "%I %p", NoMatch)]
    public void Strptime_Times_SkipNoBlanksBeforeANumber(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("2015", "%Y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("-5", "%2Y", "[-5,0,0,0,0,0,6,-1]")]
    [DataRow("+2015", "%5Y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("2015", "%+Y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("20155", "%04Y%m", "[2015,4,0,0,0,0,4,119]")]
    [DataRow("x", "%Y", NoMatch)]
    [DataRow("", "%Y", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("68", "%y", "[2068,0,0,0,0,0,6,-1]")]
    [DataRow("69", "%y", "[1969,0,0,0,0,0,2,-1]")]
    [DataRow("", "%y", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("20 15", "%C %y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("15 20", "%y %C", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("015", "%3y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("020", "%3C", "[2000,0,0,0,0,0,5,-1]")]
    [DataRow("2015", "%EY", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("d", "%EOd", "[1900,0,0,0,0,0,6,-1]")]
    public void Strptime_Years_TakeSignsAndWidths(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("2015 64", "%Y %j", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 366", "%Y %j", "[2016,0,1,0,0,0,5,0]")]
    [DataRow("2015 5 64", "%Y %m %j", "[2015,4,-56,0,0,0,4,63]")]
    [DataRow("2015 10 4", "%Y %U %w", "[2015,2,12,0,0,0,4,70]")]
    [DataRow("2015 10", "%Y %W", "[2015,2,9,0,0,0,1,67]")]
    [DataRow("2015 10", "%Y %V", "[2015,2,2,0,0,0,1,60]")]
    [DataRow("2017 10", "%Y %V", "[2017,2,6,0,0,0,1,64]")]
    [DataRow("2016 1 4", "%Y %V %u", "[2016,0,7,0,0,0,4,6]")]
    [DataRow("2015 00", "%Y %W", NoMatch)]
    [DataRow("2012 00", "%Y %U", NoMatch)]
    [DataRow("2015 00 6", "%Y %U %w", "[2015,0,3,0,0,0,6,2]")]
    [DataRow("2015 0", "%Y %V", NoMatch)]
    [DataRow("2015-03-05 7", "%F %U", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 64 7", "%Y %j %U", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 3 10 4", "%Y %m %U %w", "[2015,2,12,0,0,0,4,70]")]
    public void Strptime_DaysAndWeeksOfTheYear_FillInTheDate(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("Thu", "%a", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("thursday", "%A", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("SunMon", "%a", NoMatch)]
    [DataRow("Foo", "%a", NoMatch)]
    [DataRow("5 March", "%d %B", "[1900,2,5,0,0,0,1,63]")]
    [DataRow("5 mar", "%d %b", "[1900,2,5,0,0,0,1,63]")]
    [DataRow("5 mar", "%d %h", "[1900,2,5,0,0,0,1,63]")]
    [DataRow("5 foo", "%d %h", NoMatch)]
    [DataRow("Mar", "%Ob", NoMatch)]
    [DataRow("Mar", "%Oh", NoMatch)]
    [DataRow("%", "%%", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("5", "%n%H", NoMatch)]
    [DataRow(" 5", "%n%H", "[1900,0,0,5,0,0,6,-1]")]
    [DataRow("  5", "%t%H", "[1900,0,0,5,0,0,6,-1]")]
    [DataRow("5", "%t%H", NoMatch)]
    [DataRow("5", "%q", NoMatch)]
    [DataRow("5", "%G", NoMatch)]
    [DataRow("5", "%", NoMatch)]
    [DataRow("+5", "%+", NoMatch)]
    [DataRow("+5", "%+ %H", NoMatch)]
    [DataRow("+5", "%+%H", NoMatch)]
    public void Strptime_NamesAndText_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("2015-03-05T23:51:47 +0100", "%FT%T %z", "[2015,2,5,15,51,47,4,63]")]
    [DataRow("2015-03-05T23:51:47 -0530", "%FT%T %z", "[2015,2,5,22,21,47,4,63]")]
    [DataRow("+01", "%z", NoMatch)]
    [DataRow("Z", "%z", NoMatch)]
    [DataRow("10 MST", "%H %Z", "[1900,0,0,10,0,0,6,-1]")]
    [DataRow("10 EST", "%H %Z", NoMatch)]
    [DataRow("10 mst", "%H %Z", NoMatch)]
    [DataRow("10 MSTX", "%H %Z", NoMatch)]
    [DataRow("10 GXT", "%H %Z", NoMatch)]
    [DataRow("10 GMX", "%H %Z", NoMatch)]
    [DataRow("10 GMT", "%H %Z", "[1969,11,31,16,59,59,3,364]")]
    [DataRow("1425599621", "%s", "[2015,2,5,16,53,41,4,63]")]
    [DataRow(" +1425599621", "%s", "[2015,2,5,16,53,41,4,63]")]
    [DataRow("-1", "%s", "[1969,11,31,16,59,59,3,364]")]
    [DataRow("x", "%sx", "[1969,11,31,17,0,0,3,364]")]
    [DataRow("67768036191676799", "%s", "[-2147481749,11,31,16,59,59,2,364]")]
    [DataRow("67768036191676800", "%s", NoMatch)]
    [DataRow("99999999999999999999", "%s", NoMatch)]
    public void Strptime_OffsetsZonesAndSeconds_ConvertToLocalTime(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    /// <summary>jq itself ends on a failed <c>assert</c> here, exit code 134; the answers are snip's own (ADR-0211).</summary>
    [TestMethod]
    [DataRow("64", "%j", "[1900,0,0,0,0,0,6,-1]")]
    [DataRow("2015 9 64", "%Y %d %j", "[2015,2,9,0,0,0,1,67]")]
    [DataRow("2015-03-05 7", "%Y-%m-%d %j", "[2015,2,5,0,0,0,4,63]")]
    public void Strptime_DayOfTheYearThatIsNotTheDates_AnswersWhereJqAborts(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("\"2015-03-05T23:51:47Z\"|fromdate", "1425599507")]
    [DataRow("1425599621|todate", "\"2015-03-05T23:53:41Z\"")]
    public void Fromdate_IsoTimes_MatchEveryPlatform(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.MacOS));
    }

    private static void AssertParses(string input, string format, string expected)
    {
        string wanted = expected == NoMatch ? $": date \"{input}\" does not match format \"{format}\"" : expected;
        Assert.AreEqual(wanted, DateProgramRunner.Run($"\"{input}\"|strptime(\"{format}\")", Mountain, JqDatePlatform.MacOS));
    }
}
