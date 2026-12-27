namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// The local time of jq-1.8.2's Linux build from zone files and <c>TZ</c> strings, each answer measured with it in a
/// container (ADR-0525).
/// </summary>
[TestClass]
public sealed class JqGlibcLocalZoneTests
{
    private const string Format = "strflocaltime(\"%F %T %z %Z\")";

    private const string Database = "/usr/share/zoneinfo/";

    [TestMethod]
    [DataRow("-3000000000", "1874-12-07 13:43:58 -0456 LMT")]
    [DataRow("-2717650801", "1883-11-18 12:03:57 -0456 LMT")]
    [DataRow("0", "1969-12-31 19:00:00 -0500 EST")]
    [DataRow("1425599621", "2015-03-05 18:53:41 -0500 EST")]
    [DataRow("1440000000", "2015-08-19 12:00:00 -0400 EDT")]
    [DataRow("4000000000", "2096-10-02 03:06:40 -0400 EDT")]
    public void LocalTime_ZoneFile_HasTheAbbreviationAndOffsetOfTheInstant(string seconds, string expected)
    {
        Assert.AreEqual(Quoted(expected), Run($"{seconds} | {Format}", "America/New_York"));
    }

    // A local time clocks repeat is the one the last mktime's offset leads to, as in jq.
    [TestMethod]
    public void LocalTime_AtTheChangeFromLocalMeanTime_KeepsTheOffsetOfTheTimeBefore()
    {
        Assert.AreEqual(
            "\"1883-11-18 12:03:57 -0456 LMT\"\n\"1883-11-18 12:00:00 -0456 LMT\"",
            Run($"-2717650801, -2717650800 | {Format}", "America/New_York"));
    }

    [TestMethod]
    [DataRow(null, "/etc/localtime")]
    [DataRow("", Database + "Universal")]
    [DataRow(":America/New_York", Database + "America/New_York")]
    [DataRow("/some/file", "/some/file")]
    public void LocalTime_VariableOfAFile_ReadsThatFile(string? variable, string path)
    {
        JqZoneSource source = TzifFixture.Source(null, (path, TzifFixture.NewYork()));

        Assert.AreEqual(Quoted("2015-08-19 12:00:00 -0400 EDT"), Run($"1440000000 | {Format}", variable, source));
    }

    [TestMethod]
    [DataRow("/zones", "/zones/Zone")]
    [DataRow("", Database + "Zone")]
    public void LocalTime_FolderVariable_ReplacesTheDatabaseUnlessEmpty(string folder, string path)
    {
        JqZoneSource source = TzifFixture.Source(folder, (path, TzifFixture.NewYork()));

        Assert.AreEqual(Quoted("2015-08-19 12:00:00 -0400 EDT"), Run($"1440000000 | {Format}", "Zone", source));
    }

    // With no /etc/localtime to read, the zone .NET gives stays: here Arizona.
    [TestMethod]
    public void LocalTime_VariableUnsetAndNoSystemFile_UsesTheClocksZone()
    {
        Assert.AreEqual(Quoted("1969-12-31 17:00:00 -0700 US Mountain Standard Time"), Run($"0 | {Format}", null));
    }

    [TestMethod]
    [DataRow("IST-5:30", "2015-03-06 05:23:41 +0530 IST")]
    [DataRow(":IST-5:30", "2015-03-06 05:23:41 +0530 IST")]
    [DataRow("Bogus/Zone", "2015-03-05 23:53:41 +0000 Bogus")]
    [DataRow("europe/london", "2015-03-05 23:53:41 +0000 europe")]
    [DataRow("America/New_York ", "2015-03-05 23:53:41 +0000 America")]
    [DataRow("ABC", "2015-03-05 23:53:41 +0000 ABC")]
    [DataRow("ABC-", "2015-03-05 23:53:41 +0000 ABC")]
    [DataRow("ABC+", "2015-03-05 23:53:41 +0000 ABC")]
    [DataRow("ABC+5", "2015-03-05 18:53:41 -0500 ABC")]
    [DataRow("ABC-5", "2015-03-06 04:53:41 +0500 ABC")]
    [DataRow("ABC005", "2015-03-05 18:53:41 -0500 ABC")]
    [DataRow("ABC5:45:30", "2015-03-05 18:08:11 -0545 ABC")]
    [DataRow("ABC5:60", "2015-03-05 17:54:41 -0559 ABC")]
    [DataRow("ABC5:30:99", "2015-03-05 18:22:42 -0530 ABC")]
    [DataRow("ABC25", "2015-03-04 23:53:41 -2400 ABC")]
    [DataRow("ABC1234", "2015-03-04 23:53:41 -2400 ABC")]
    [DataRow("<+0330>-3:30", "2015-03-06 03:23:41 +0330 +0330")]
    [DataRow("<abc-d>3", "2015-03-05 20:53:41 -0300 abc-d")]
    [DataRow("ABCDEFGHIJKLMNOP3", "2015-03-05 20:53:41 -0300 ABCDEFGHIJKLMNOP")]
    [DataRow(":", "2015-03-05 23:53:41 +0000 UTC")]
    [DataRow("::Europe/London", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("Ab/c", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("AB3", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("<A>3", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("<ABC", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("<AB$>3", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("123", "2015-03-05 23:53:41 +0000 ")]
    [DataRow(" ", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("/etc/passwd", "2015-03-05 23:53:41 +0000 ")]
    public void LocalTime_VariableNamingNoFile_IsReadAsAPosixString(string variable, string expected)
    {
        Assert.AreEqual(Quoted(expected), Run($"1425599621 | {Format}", variable));
    }

    // 2015-01-01 00:00, 2015-03-08 07:00, 2015-07-01 00:00, 2015-11-01 06:00 and 2016-01-01 05:00 UTC, and 1874.
    [TestMethod]
    [DataRow("EST5EDT4,M3.2.0,M11.1.0", "-0500 EST|-0400 EDT|-0400 EDT|-0500 EST|-0500 EST|-0500 EST")]
    [DataRow("AAA5BBB", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB4", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,M3.2.0", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,M3.2.0,M11.1.0x", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB3:30,J60,J300", "-0500 AAA|-0330 BBB|-0330 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,59,299/3", "-0500 AAA|-0400 BBB|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA-10BBB,M10.1.0,M4.1.0/3", "+1100 BBB|+1100 BBB|+1000 AAA|+1100 BBB|+1100 BBB|+1100 BBB")]
    [DataRow("AAA5BBB,J100/,J200", "-0500 AAA|-0500 AAA|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,J100/2:70:80,J200", "-0500 AAA|-0500 AAA|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,J100/167,J200/-167", "-0500 AAA|-0500 AAA|-0400 BBB|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5<B+1>,J100,J200", "-0500 AAA|-0500 AAA|-0400 B+1|-0500 AAA|-0500 AAA|-0500 AAA")]
    [DataRow("AAA5BBB,J1/-24,J200/48:30:10", "-0400 BBB|-0400 BBB|-0400 BBB|-0500 AAA|-0400 BBB|-0500 AAA")]
    [DataRow("AAA5BBB x", "-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB")]
    [DataRow("AAA5BBB4x,J100,J200", "-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB")]
    [DataRow("AAA5BBB,366,100", "-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB|-0400 BBB")]
    public void LocalTime_PosixRules_ChangeAsJqDoes(string variable, string expected)
    {
        const string Program = "[1420070400,1425799800,1435708800,1446364800,1451624400,-3000000000] | .[] | strflocaltime(\"%z %Z\")";

        Assert.AreEqual(Quoted(expected), Run(Program, variable).Replace("\"\n\"", "|", StringComparison.Ordinal));
    }

    // A rule that cannot be read leaves both changes on the 1st of January, as jq was measured to do for "x". For a
    // month that does not exist jq answers from what its parser kept, which snip does not copy (KnownDifferences.txt).
    [TestMethod]
    [DataRow("AAA5BBB,x")]
    [DataRow("AAA5BBB,J60,x")]
    [DataRow("AAA5BBB,M13.2.0,M11.1.0")]
    [DataRow("AAA5BBB,M3,M11.1.0")]
    public void LocalTime_PosixRulesThatCannotBeRead_LeaveTheFirstOfJanuary(string variable)
    {
        Assert.AreEqual(Quoted("2015-06-30 20:00:00 -0400 BBB"), Run($"1435708800 | {Format}", variable));
    }

    // The last Sunday of December is its fourth in 2015, so week 5 steps back a week.
    [TestMethod]
    [DataRow("1451188800", "2015-12-26 23:00:00 -0500 AAA")]
    [DataRow("1451199600", "2015-12-27 03:00:00 -0400 BBB")]
    public void LocalTime_PosixRuleOfTheLastWeekOfDecember_ChangesOnItsLastSunday(string seconds, string expected)
    {
        Assert.AreEqual(Quoted(expected), Run($"{seconds} | {Format}", "AAA5BBB,M12.5.0,M12.5.6/23"));
    }

    // glibc reads no name after "ABC5" here, so daylight saving time has no name and no offset.
    [TestMethod]
    [DataRow("ABC5x", "0", "1969-12-31 19:00:00 +0000 ")]
    [DataRow("ABC5x", "1425599621", "2015-03-05 23:53:41 +0000 ")]
    [DataRow("AAA5 BBB", "1425599621", "2015-03-05 23:53:41 +0000 ")]
    public void LocalTime_PosixStringWithAnUnreadableSecondName_HasNoNameForIt(string variable, string seconds, string expected)
    {
        Assert.AreEqual(Quoted(expected), Run($"{seconds} | {Format}", variable));
    }

    // Three types: DDD, daylight saving time an hour east; SSS two hours east; TTT three.
    [TestMethod]
    [DataRow("", "", '2', "+0200 SSS|+0200 SSS|+0200 SSS")]
    [DataRow("1000000:0 2000000:2", "", '2', "+0200 SSS|+0100 DDD|+0300 TTT")]
    [DataRow("1000000:1 2000000:2", "", '\0', "+0200 SSS|+0200 SSS|+0300 TTT")]
    [DataRow("1000000:2 2000000:1", "QQQ-4RRR,M3.2.0,M11.1.0", '2', "+0200 SSS|+0300 TTT|+0500 RRR")]
    [DataRow("", "QQQ-4", '2', "+0200 SSS|+0200 SSS|+0200 SSS")]
    public void LocalTime_HandMadeZoneFile_AnswersAsJqDoes(string changes, string closing, char version, string expected)
    {
        (long, byte)[] parsed =
        [
            .. changes.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(change => change.Split(':'))
                .Select(parts => (long.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), byte.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))),
        ];
        byte[] file = TzifFixture.Make(parsed, [(3600, true, 0), (7200, false, 4), (10800, false, 8)], "DDD\0SSS\0TTT\0", closing, (byte)version);
        JqZoneSource source = TzifFixture.Source(null, ("/file", file));

        Assert.AreEqual(Quoted(expected), RunJoined("[0, 1500000, 1440000000] | .[] | strflocaltime(\"%z %Z\")", "/file", source));
    }

    // A zone file read before and after its rules changed: AAT by the listed changes, then CCT and DDT by the closing string.
    [TestMethod]
    public void LocalTime_ZoneWhoseRulesChanged_HasEachTimesOwnAbbreviations()
    {
        byte[] file = TzifFixture.Make(
            [(1_000_000, 1), (2_000_000, 0), (1_000_000_000, 2)],
            [(3600, false, 0), (7200, true, 4), (10800, false, 8)],
            "AAT\0BBT\0CCT\0",
            "CCT-3DDT,M3.5.0,M10.5.0");
        JqZoneSource source = TzifFixture.Source(null, ("/file", file));

        Assert.AreEqual(
            Quoted("+0200 BBT|+0100 AAT|+0300 CCT|+0400 DDT"),
            RunJoined("[1500000, 3000000, 1420070400, 1440000000] | .[] | strflocaltime(\"%z %Z\")", "/file", source));
    }

    [TestMethod]
    public void LocalTime_AHandMadeFileWithoutAStandardType_UsesItsFirstType()
    {
        JqZoneSource source = TzifFixture.Source(null, ("/file", TzifFixture.Make([], [(3600, true, 0)], "DDD\0")));

        Assert.AreEqual(Quoted("1970-01-01 01:00:00 +0100 DDD"), Run($"0 | {Format}", "/file", source));
    }

    private static string Quoted(string text) => "\"" + text + "\"";

    private static string RunJoined(string program, string variable, JqZoneSource source) =>
        Run(program, variable, source).Replace("\"\n\"", "|", StringComparison.Ordinal);

    private static string Run(string program, string? variable, JqZoneSource? source = null) =>
        DateProgramRunner.Run(program, null, JqDatePlatform.Linux, variable, source ?? SourceFor(variable));

    private static JqZoneSource SourceFor(string? variable) => variable is "America/New_York"
        ? TzifFixture.Source(null, (Database + "America/New_York", TzifFixture.NewYork()))
        : TzifFixture.Source(null);
}
