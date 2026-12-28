namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// The local time of jq-1.8.2's macOS builds from zone files and <c>TZ</c> strings. These answers follow Apple's
/// published Libc source (ADR-0525); those of the tests named as measured are what jq wrote on macOS (ADR-0571).
/// </summary>
[TestClass]
public sealed class JqAppleLocalZoneTests
{
    private const string Format = "strflocaltime(\"%z %Z\")";

    private const string NewYork = "/usr/share/zoneinfo/America/New_York";

    [TestMethod]
    [DataRow("America/New_York")]
    [DataRow(":America/New_York")]
    [DataRow(NewYork)]
    [DataRow(null)]
    public void LocalTime_ZoneFile_HasTheAbbreviationOfTheInstant(string? variable)
    {
        // LMT until 1970: Apple's mktime makes nothing before 1900, so only a later change shows an older name.
        byte[] file = TzifFixture.Make([(0, 2)], [(-17762, false, 0), (-14400, true, 4), (-18000, false, 8)], "LMT\0EDT\0EST\0", "EST5EDT,M3.2.0,M11.1.0");
        JqZoneSource source = TzifFixture.Source("/elsewhere", (NewYork, file), ("/etc/localtime", file));

        // %z is the standard offset outside daylight saving time, as measured with other zones (ADR-0211).
        Assert.AreEqual("-0500 LMT|-0400 EDT", Run($"-1000000, 1440000000 | {Format}", variable, source));
    }

    [TestMethod]
    [DataRow("", "+0000 UTC")]
    [DataRow(":", "+0000 UTC")]
    [DataRow("Bogus/Zone", "+0000 UTC")]
    [DataRow("ABC", "+0000 UTC")]
    [DataRow(":IST-5:30", "+0000 UTC")]
    [DataRow("IST-5:30", "+0530 IST")]
    [DataRow("IST+5", "-0500 IST")]
    [DataRow("<+03>-3", "+0300 +03")]
    [DataRow("<+03-3", "+0000 UTC")]
    [DataRow("IST-200", "+0000 UTC")]
    [DataRow("IST-5:60", "+0000 UTC")]
    [DataRow("IST-5:00:61", "+0000 UTC")]
    [DataRow("IST-5:", "+0000 UTC")]
    [DataRow("AAA5BBB", "-0400 BBB")]
    [DataRow("AAA5<BBB>3", "-0300 BBB")]
    [DataRow("AAA5<BBB", "+0000 UTC")]
    [DataRow("AAA5BBB+", "+0000 UTC")]
    [DataRow("AAA5BBB,M3.2.0,M11.1.0", "-0400 BBB")]
    [DataRow("AAA5BBB4;M3.2.0/2,M11.1.0/2", "-0400 BBB")]
    [DataRow("AAA5BBB,J60,J300", "-0400 BBB")]
    [DataRow("AAA5BBB,59,299/-3", "-0400 BBB")]
    [DataRow("AAA5BBB,M3.2.0", "+0000 UTC")]
    [DataRow("AAA5BBB x", "-0400 BBB x")]
    [DataRow("AAA5BBB3x", "+0000 UTC")]
    [DataRow("AAA5BBB3;M3.2.0,M11.1.0", "-0300 BBB")]
    [DataRow("AAA5BBB,J60,J300x", "+0000 UTC")]
    [DataRow("AAA5BBB,J0,J300", "+0000 UTC")]
    [DataRow("AAA5BBB,J60,J366", "+0000 UTC")]
    [DataRow("AAA5BBB,366,J300", "+0000 UTC")]
    [DataRow("AAA5BBB,x,J300", "+0000 UTC")]
    [DataRow("AAA5BBB,M13.2.0,M11.1.0", "+0000 UTC")]
    [DataRow("AAA5BBB,M3.6.0,M11.1.0", "+0000 UTC")]
    [DataRow("AAA5BBB,M3.2.7,M11.1.0", "+0000 UTC")]
    [DataRow("AAA5BBB,M3,M11.1.0", "+0000 UTC")]
    [DataRow("AAA5BBB,J60/x,J300", "+0000 UTC")]
    public void LocalTime_VariableNamingNoFile_IsTakenWholeOrAsUtc(string variable, string expected)
    {
        // 2015-07-01T00:00:00Z.
        Assert.AreEqual(expected, Run($"1435708800 | {Format}", variable, TzifFixture.Source(null)));
    }

    [TestMethod]
    public void LocalTime_PosixRulesBefore1970_AreStandardTime()
    {
        // A southern zone, whose January is daylight saving time.
        Assert.AreEqual(
            "+1000 AAA|+1100 BBB",
            Run($"-31000000, 1420070400 | {Format}", "AAA-10BBB,M10.1.0,M4.1.0/3", TzifFixture.Source(null)));
    }

    // The measured rows: -3000000000 is in 1874, before each zone's first change and before mktime makes anything.
    [TestMethod]
    [DataRow(-17762, "LMT", -18000, "EST", "1874-12-07 13:43:58 -0500 LMT -1")]
    [DataRow(-1521, "LMT", 0, "GMT", "1874-12-07 18:14:39 +0000 LMT -1")]
    [DataRow(-2588, "LMT", 0, "GMT", "1874-12-07 17:56:52 +0000 LMT -1")]
    [DataRow(19270, "MMT", 19800, "IST", "1874-12-08 00:01:10 +0530 MMT -1")]
    public void Strflocaltime_BeforeTheFirstChange_NamesTheTimeThenAsMeasuredOnMacOS(
        int firstOffset, string firstName, int laterOffset, string laterName, string expected)
    {
        byte[] file = TzifFixture.Make(
            [(-1_000_000_000, 1)], [(firstOffset, false, 0), (laterOffset, false, 4)], $"{firstName}\0{laterName}\0");
        JqZoneSource source = TzifFixture.Source(null, ("/usr/share/zoneinfo/Measured/Zone", file));

        Assert.AreEqual(expected, Run("-3000000000 | strflocaltime(\"%F %T %z %Z %s\")", "Measured/Zone", source));
    }

    [TestMethod]
    [DataRow("[1874,11,7,0,0,0] | strflocaltime(\"%Z\")", "EST")]
    [DataRow("(-3000000000 | localtime) as $old | 1440000000 | localtime | $old | strflocaltime(\"%Z\")", "LMT")]
    [DataRow("(-3000000000, 0 | localtime) as $any | [1874,11,7,0,0,0] | strflocaltime(\"%Z\")", "LMT|EST")]
    public void Strflocaltime_FieldsMktimeRefuses_TakeTheStandardNameLocaltimeLastGave(string program, string expected)
    {
        JqZoneSource source = TzifFixture.Source(null, (NewYork, TzifFixture.NewYork()));

        Assert.AreEqual(expected, Run(program, "America/New_York", source));
    }

    [TestMethod]
    public void LocalTime_SouthernRulesBeforeTheFirstChangeOf1970_IsStandardTimeAsMeasuredOnMacOS()
    {
        Assert.AreEqual(
            "1970-01-01 10:00:00 +1000 AAA 0",
            Run("0 | strflocaltime(\"%F %T %z %Z %s\")", "AAA-10BBB,M10.1.0,M4.1.0/3", TzifFixture.Source(null)));
    }

    [TestMethod]
    [DataRow("America/New_York")]
    [DataRow("EST5EDT")]
    public void Strptime_ZoneName_TakesEitherNameOfTheZone(string variable)
    {
        JqZoneSource source = TzifFixture.Source(null, (NewYork, TzifFixture.NewYork()));

        string output = Run("\"2015 EST\", \"2015 EDT\", \"2015 LMT\" | try (strptime(\"%Y %Z\") | .[0]) catch \"no\"", variable, source);

        // New York's file still lists LMT, but its last standard type is EST.
        Assert.AreEqual("2015|2015|no", output.Replace('\n', '|').Replace("\"", string.Empty, StringComparison.Ordinal));
    }

    private static string Run(string program, string? variable, JqZoneSource source) =>
        DateProgramRunner.Run(program, null, JqDatePlatform.MacOS, variable, source)
            .Replace("\"\n\"", "|", StringComparison.Ordinal)
            .Trim('"');
}
