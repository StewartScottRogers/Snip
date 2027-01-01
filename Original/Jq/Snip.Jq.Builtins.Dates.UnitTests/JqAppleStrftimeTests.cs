namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strftime/1</c> as jq-1.8.2's macOS build answers, measured on macOS 26 in the C locale (ADR-0211).
/// </summary>
[TestClass]
public sealed class JqAppleStrftimeTests
{
    [TestMethod]
    [DataRow("%a|%A|%b|%B|%h", "Thu|Thursday|Mar|March|Mar")]
    [DataRow("%c|%x|%X|%r", "Thu Mar  5 23:53:41 2015|03/05/15|23:53:41|11:53:41 PM")]
    [DataRow("%D|%F|%R|%T", "03/05/15|2015-03-05|23:53|23:53:41")]
    [DataRow("%C|%y|%Y|%g|%G", "20|15|2015|15|2015")]
    [DataRow("%d|%e|%H|%I|%k|%l|%m|%M|%S", "05| 5|23|11|23|11|03|53|41")]
    [DataRow("%j|%U|%V|%W|%u|%w", "064|09|10|09|4|4")]
    [DataRow("%p|%s|%z|%Z|%%", "PM|1425599621|+0000|UTC|%")]
    [DataRow("%+|%v", "Thu Mar  5 23:53:41 UTC 2015| 5-Mar-2015")]
    [DataRow("%n%t", "\\n\\t")]
    public void Strftime_EachConversion_MatchesJq(string format, string expected)
    {
        AssertFormats("1425599621", format, expected);
    }

    [TestMethod]
    [DataRow("%f|%q|%J|%:z|%P|%5d|%^a|%#a", "f|q|J|:z|P|5d|^a|#a")]
    [DataRow("%", "%")]
    [DataRow("x%", "x%")]
    [DataRow("%E", "E")]
    [DataRow("%EEd|%_-d", "Ed|-d")]
    public void Strftime_UnknownConversion_WritesItsCharacter(string format, string expected)
    {
        AssertFormats("1425599621", format, expected);
    }

    [TestMethod]
    [DataRow("%-d|%_d|%0e|%-e|%_m|%-j|%_j", "5| 5|05|5| 3|64| 64")]
    [DataRow("%Ed|%Od|%-Ed|%E-d|%EY", "05|05|5|5|2015")]
    [DataRow("%_z|%-z", "+   0|+0")]
    public void Strftime_PaddingFlagsAndModifiers_MatchJq(string format, string expected)
    {
        AssertFormats("1425599621", format, expected);
    }

    [TestMethod]
    [DataRow("[7,0,1]", "%Y|%C|%y|%F|%G|%g", "0007|00|07|0007-01-01|0006|06")]
    [DataRow("[-1,5,1]", "%Y|%C|%y", "-001|-0|01")]
    [DataRow("[-123,5,1]", "%Y|%C|%y", "-123|-1|23")]
    [DataRow("[2015,0,4]", "%u|%w|%U|%W", "7|0|01|00")]
    [DataRow("[1800,12,1,0,0,0,7,0]", "%a|%A|%b|%B", "?|?|?|?")]
    [DataRow("1425513600", "%k|%l|%I|%p", " 0|12|12|AM")]
    [DataRow("[1800,14,40,30,70,70,9,400]", "%F %T %a %A %b %j %U %W %V %G", "1800-15-40 30:70:70 ? ? ? 401 56 57 01 1801")]
    [DataRow("[1800,-1,0,-1,-1,-1,-1,-1]", "%j %U %W %V %G %u %w %I %p", "000 01 01 52 1799 -1 -1 -1 AM")]
    [DataRow("[1159,-3,57,31,53,53,8,384]", "%j %U %W %G-%V %g", "385 54 54 1160-01 60")]
    public void Strftime_YearsAndDaysAtTheirEdges_MatchJq(string input, string format, string expected)
    {
        AssertFormats(input, format, expected);
    }

    [TestMethod]
    [DataRow("%c%c%c%c%c")]
    public void Strftime_ResultLongerThanJqsBuffer_Fails(string format)
    {
        Assert.AreEqual(": strftime/1: unknown system failure", Run("1425599621", format));
    }

    [TestMethod]
    public void Strftime_EmptyFormat_WritesNothing()
    {
        AssertFormats("1425599621", string.Empty, string.Empty);
    }

    [TestMethod]
    public void Format_NamelessZone_FailsAsAnEmptyResultDoes()
    {
        Assert.IsNull(JqAppleStrftime.Format(new JqBrokenDownTime(), "%Z", TimeSpan.Zero, () => 0, "%m/%d/%y"));
    }

    [TestMethod]
    public void Format_NullFormat_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqAppleStrftime.Format(new JqBrokenDownTime(), null!, TimeSpan.Zero, () => 0, "%m/%d/%y"));
    }

    private static void AssertFormats(string input, string format, string expected) => Assert.AreEqual($"\"{expected}\"", Run(input, format));

    private static string Run(string input, string format)
    {
        return DateProgramRunner.Run($"{input}|strftime(\"{format}\")", FixedClock.Arizona, JqDatePlatform.MacOS);
    }
}
