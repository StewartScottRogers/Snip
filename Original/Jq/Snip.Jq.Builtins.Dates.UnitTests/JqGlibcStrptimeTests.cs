namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strptime/1</c> against jq-1.8.2's Linux build, measured with <c>TZ=MST7</c> (ADR-0211). glibc skips blanks before a
/// number and works out the days of the week and of the year itself.
/// </summary>
[TestClass]
public sealed class JqGlibcStrptimeTests
{
    [TestMethod]
    [DataRow(" 5", "%d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("05", "%d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("5", "%d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("32", "%d", "no match")]
    [DataRow("0", "%d", "no match")]
    [DataRow("", "%d", "no match")]
    [DataRow("x", "%d", "no match")]
    [DataRow("5", "%H", "[1900,0,0,5,0,0,8,367]")]
    [DataRow(" 23", "%k", "[1900,0,0,23,0,0,8,367]")]
    [DataRow("24", "%H", "no match")]
    [DataRow("59", "%M", "[1900,0,0,0,59,0,8,367]")]
    [DataRow("60", "%M", "no match")]
    [DataRow("61", "%S", "[1900,0,0,0,0,61,8,367]")]
    [DataRow("62", "%S", "no match")]
    [DataRow("5", "%m", "[1900,4,0,0,0,0,1,119]")]
    [DataRow("13", "%m", "no match")]
    [DataRow("2015", "%Y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("20151", "%Y", "no match")]
    [DataRow("20155", "%4Y%m", "[2015,4,0,0,0,0,4,119]")]
    [DataRow("5", "%-d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("5", "%_3d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("5", "%3-d", "no match")]
    [DataRow("64", "%j", "[1900,0,0,0,0,0,8,63]")]
    [DataRow("366", "%j", "[1900,0,0,0,0,0,8,365]")]
    [DataRow("367", "%j", "no match")]
    [DataRow("15", "%g", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("2015", "%G", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("x", "%G", "no match")]
    [DataRow("10", "%V", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("7", "%u", "[1900,0,0,0,0,0,0,367]")]
    [DataRow("0", "%w", "[1900,0,0,0,0,0,0,367]")]
    [DataRow("x", "%s", "no match")]
    public void Strptime_Numbers_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("03/05/15", "%D", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("03/05/68", "%x", "[2068,2,5,0,0,0,1,64]")]
    [DataRow("03/05/69", "%x", "[1969,2,5,0,0,0,3,63]")]
    [DataRow("2015-03-05", "%F", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("Thu Mar  5 23:53:41 2015", "%c", "[2015,2,5,23,53,41,4,63]")]
    [DataRow("20", "%C", "[2000,0,0,0,0,0,5,-1]")]
    [DataRow("20 15", "%C %y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("20 15", "%C %Oy", "[2000,0,0,0,0,0,5,-1]")]
    [DataRow("2015 19", "%Y %C", "[1900,0,0,0,0,0,0,-1]")]
    [DataRow("20", "%y", "[2020,0,0,0,0,0,2,-1]")]
    [DataRow("2015 64", "%Y %j", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 366", "%Y %j", "[2015,11,32,0,0,0,5,365]")]
    [DataRow("2015 64 9", "%Y %j %d", "[2015,2,9,0,0,0,1,63]")]
    [DataRow("2015 5 64", "%Y %m %j", "[2015,4,5,0,0,0,2,63]")]
    [DataRow("0-1-1", "%Y-%m-%d", "[0,0,1,0,0,0,0,0]")]
    [DataRow("0-3-1", "%Y-%m-%d", "[0,2,1,0,0,0,3,60]")]
    [DataRow("2015-03-05 7", "%Y-%m-%d %j", "[2015,2,5,0,0,0,4,6]")]
    public void Strptime_Dates_GetTheDaysGlibcWorksOut(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("9 46930 Friday- 28", "%m %Y%C %a-%W", "[0,8,13,0,0,0,5,194]")]
    [DataRow("Thu 2015 10", "%a %Y %W", "[2015,2,12,0,0,0,4,70]")]
    [DataRow("10 4", "%U %w", "[1900,2,15,0,0,0,4,73]")]
    [DataRow("2015 10 4", "%Y %U %w", "[2015,2,12,0,0,0,4,70]")]
    [DataRow("2015 10 4", "%Y %W %w", "[2015,2,12,0,0,0,4,70]")]
    [DataRow("2015 10 11 4", "%Y %W %U %w", "[2015,2,19,0,0,0,4,77]")]
    [DataRow("2015 10", "%Y %U", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("2015 53 6", "%Y %U %w", "[2015,11,40,0,0,0,6,373]")]
    [DataRow("2015 00 0", "%Y %U %w", "[2015,-1,-258,0,0,0,0,-4]")]
    [DataRow("2016 00 0", "%Y %U %w", "[2016,-1,-369,0,0,0,0,-5]")]
    [DataRow("2015 00 0 5", "%Y %U %w %d", "[2015,-1,5,0,0,0,0,-4]")]
    [DataRow("2015 10 4 200", "%Y %U %w %j", "[2015,6,19,0,0,0,4,199]")]
    public void Strptime_WeeksOfTheYear_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("5", "%I", "[1900,0,0,5,0,0,8,367]")]
    [DataRow("5 PM", "%I %p", "[1900,0,0,17,0,0,8,367]")]
    [DataRow("12 AM", "%I %p", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("12 PM", "%I %p", "[1900,0,0,12,0,0,8,367]")]
    [DataRow("pm 5", "%p %I", "[1900,0,0,17,0,0,8,367]")]
    [DataRow("PM", "%p", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("XM", "%p", "no match")]
    [DataRow("5 6 PM", "%I %H %p", "[1900,0,0,6,0,0,8,367]")]
    [DataRow("11:53:41 PM", "%r", "[1900,0,0,23,53,41,8,367]")]
    [DataRow("23:53", "%R", "[1900,0,0,23,53,0,8,367]")]
    [DataRow("23:53:41", "%T", "[1900,0,0,23,53,41,8,367]")]
    [DataRow("23:53:41", "%X", "[1900,0,0,23,53,41,8,367]")]
    public void Strptime_Times_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("Thu", "%a", "[1900,0,0,0,0,0,4,367]")]
    [DataRow("thursday", "%A", "[1900,0,0,0,0,0,4,367]")]
    [DataRow("Thx", "%a", "no match")]
    [DataRow("Mar", "%b", "[1900,2,0,0,0,0,3,58]")]
    [DataRow("MARCH", "%B", "[1900,2,0,0,0,0,3,58]")]
    [DataRow("mar", "%h", "[1900,2,0,0,0,0,3,58]")]
    [DataRow(" Mar", "%b", "no match")]
    [DataRow("Foo", "%b", "no match")]
    [DataRow("SunMon", "%a", "[1900,0,0,0,0,0,1,367]")]
    [DataRow("MonSun", "%a", "no match")]
    [DataRow("SunMonday Tue", "%a %a", "[1900,0,0,0,0,0,2,367]")]
    public void Strptime_Names_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("Z", "%z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("z", "%z", "no match")]
    [DataRow("+05", "%z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("-0530", "%z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("+05:30", "%z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("+05:3", "%z", "no match")]
    [DataRow("+053", "%z", "no match")]
    [DataRow("+0560", "%z", "no match")]
    [DataRow(" +0530", "%z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("+", "%z", "no match")]
    [DataRow("0530", "%z", "no match")]
    [DataRow("GMT", "%Z", "[1900,0,0,0,0,0,8,367]")]
    [DataRow(" any-word more", "%Z", "[1900,0,0,0,0,0,8,367,\" more\"]")]
    [DataRow("", "%Z", "[1900,0,0,0,0,0,8,367]")]
    public void Strptime_ZonesAndOffsets_AreReadAndDropped(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("5", "%n%t%d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("5   3", "%d %m", "[1900,2,5,0,0,0,1,63]")]
    [DataRow("%", "%%", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("x", "%%", "no match")]
    [DataRow("a5", "a%d", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("b5", "a%d", "no match")]
    [DataRow("5 rest", "%d", "[1900,0,5,0,0,0,5,4,\" rest\"]")]
    [DataRow("5rest", "%d", "no match")]
    [DataRow("5", "%f", "no match")]
    [DataRow("5", "%q", "no match")]
    [DataRow("pm", "%P", "no match")]
    [DataRow("x", "%+", "no match")]
    [DataRow("5", "%", "no match")]
    [DataRow("5", "%5", "no match")]
    [DataRow("", "%", "no match")]
    public void Strptime_TextAndUnknownConversions_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    [TestMethod]
    [DataRow("5 May", "%Od %B", "[1900,4,5,0,0,0,6,124]")]
    [DataRow("May", "%OB", "[1900,4,0,0,0,0,1,119]")]
    [DataRow("5 3", "%Od %Om", "no match")]
    [DataRow("2015", "%EY", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("35 13", "%Ey", "[2013,0,0,0,0,0,1,-1]")]
    [DataRow("3513", "%Ey", "no match")]
    [DataRow("x", "%Ey", "no match")]
    [DataRow("20 15", "%EC %y", "[2015,0,0,0,0,0,3,-1]")]
    [DataRow("5", "%Ed", "no match")]
    [DataRow("2015 20", "%EY %EC", "[2000,0,0,0,0,0,5,-1]")]
    [DataRow("5 2015", "%Od %EY", "no match")]
    [DataRow("2015 5 3", "%EY %Od %Om", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("2015 Thursday", "%EY %A", "[2015,0,0,0,0,0,4,-1]")]
    [DataRow("2015 Thu", "%EY %a", "no match")]
    [DataRow("2015 Thu", "%EY %aThu", "[2015,0,0,0,0,0,4,-1]")]
    [DataRow("2015 SunMon", "%EY %aMon", "[2015,0,0,0,0,0,1,-1]")]
    [DataRow("5", "%l", "[1900,0,0,5,0,0,8,367]")]
    [DataRow("5", "%Oe", "[1900,0,5,0,0,0,5,4]")]
    [DataRow("5", "%OH", "[1900,0,0,5,0,0,8,367]")]
    [DataRow("5", "%OI", "[1900,0,0,5,0,0,8,367]")]
    [DataRow("5", "%OM", "[1900,0,0,0,5,0,8,367]")]
    [DataRow("5", "%OS", "[1900,0,0,0,0,5,8,367]")]
    [DataRow("5", "%OU", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("5", "%OV", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("5", "%OW", "[1900,0,0,0,0,0,8,367]")]
    [DataRow("5", "%Ow", "[1900,0,0,0,0,0,5,367]")]
    [DataRow("5", "%Oy", "[2005,0,0,0,0,0,5,-1]")]
    [DataRow("Mar", "%Ob", "[1900,2,0,0,0,0,3,58]")]
    [DataRow("Mar", "%Oh", "[1900,2,0,0,0,0,3,58]")]
    [DataRow("2015", "%OY", "no match")]
    [DataRow("Thu Mar  5 23:53:41 2015", "%Ec", "[2015,2,5,23,53,41,4,63]")]
    [DataRow("03/05/15", "%Ex", "[2015,2,5,0,0,0,4,63]")]
    [DataRow("23:53:41", "%EX", "[1900,0,0,23,53,41,8,367]")]
    [DataRow("53 thu 10", "%W %a %m", "[1900,9,34,0,0,0,4,306]")]
    public void Strptime_AlternativeForms_MatchJq(string input, string format, string expected)
    {
        AssertParses(input, format, expected);
    }

    private static void AssertParses(string input, string format, string expected)
    {
        string wanted = expected == "no match" ? $": date \"{input}\" does not match format \"{format}\"" : expected;
        Assert.AreEqual(wanted, DateProgramRunner.Run($"\"{input}\"|strptime(\"{format}\")", FixedClock.Arizona, JqDatePlatform.Linux));
    }
}
