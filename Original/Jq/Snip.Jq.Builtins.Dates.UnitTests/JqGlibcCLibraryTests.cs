namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>gmtime</c>, <c>localtime</c>, <c>mktime</c> and the time zones of <c>strftime</c> and <c>strflocaltime</c> against
/// jq-1.8.2's Linux build (glibc, linked statically), measured in a container with <c>TZ</c> set to <c>MST7</c>,
/// <c>EST5EDT,M3.2.0,M11.1.0</c> and <c>IST-5:30</c> (ADR-0211).
/// </summary>
[TestClass]
public sealed class JqGlibcCLibraryTests
{
    /// <summary>The zone glibc builds from <c>TZ=MST7</c>.</summary>
    private static readonly TimeZoneInfo Mountain = TimeZoneInfo.CreateCustomTimeZone("MST7", TimeSpan.FromHours(-7), "MST7", "MST");

    [TestMethod]
    [DataRow("\"x\"|gmtime", ": gmtime() requires numeric inputs")]
    [DataRow("\"x\"|localtime", ": localtime() requires numeric inputs")]
    [DataRow("\"x\"|mktime", ": mktime requires array inputs")]
    public void Run_InputOfAnotherType_NamesTheFunctionAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("-1|gmtime", "[1969,11,31,23,59,59,3,364]")]
    [DataRow("-0.5|gmtime", "[1970,0,1,0,0,0.5,4,0]")]
    [DataRow("1425599621.25|gmtime", "[2015,2,5,23,53,41.25,4,63]")]
    [DataRow("-43201|gmtime", "[1969,11,31,11,59,59,3,364]")]
    [DataRow("32536850400|gmtime", "[3001,0,19,22,0,0,1,18]")]
    [DataRow("253402300800|gmtime", "[10000,0,1,0,0,0,6,0]")]
    [DataRow("1e15|gmtime", "[31690708,6,5,1,46,40,0,186]")]
    [DataRow("67768036191594751|gmtime", "[-2147481749,11,31,1,12,32,3,364]")]
    [DataRow("67768036191676800|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("-67768040609740800|gmtime", "[-2147481748,0,1,0,0,0,4,0]")]
    [DataRow("-67768040609750000|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("1e20|gmtime", ": error converting number of seconds since epoch to datetime")]
    public void Gmtime_AnySecondWhoseYearFitsAnInt_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("-1|localtime", "[1969,11,31,16,59,59,3,364]")]
    [DataRow("0|localtime", "[1969,11,31,17,0,0,3,364]")]
    [DataRow("32536800000|localtime", "[3001,0,19,1,0,0,1,18]")]
    [DataRow("253402387200|localtime", "[10000,0,1,17,0,0,6,0]")]
    [DataRow("12000000000000|localtime", "[382234,10,11,14,20,0,2,314]")]
    [DataRow("-62135596800|localtime", "[0,11,31,17,0,0,0,365]")]
    [DataRow("-99999999999|localtime", "[-1199,1,15,7,13,21,4,45]")]
    [DataRow("67768036191676799|localtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("-67768040609740800|localtime", ": error converting number of seconds since epoch to datetime")]
    public void Localtime_AnySecondWhoseYearFitsAnInt_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("[1900,0,1,0,0,0,0,0]|mktime", "-2208988800")]
    [DataRow("[1968,11,31,0,0,0,0,0]|mktime", "-31622400")]
    [DataRow("[-1,2,5]|mktime", "-62193312000")]
    [DataRow("[]|mktime", "-2209075200")]
    [DataRow("[1969,11,31,23,59,59]|mktime", ": invalid gmtime representation")]
    [DataRow("[1969,11,31,23,59,58]|mktime", ": mktime not supported on this platform")]
    [DataRow("[1969,11,31,23,59,57]|mktime", "-3")]
    [DataRow("[2015,14,35,25,61,61,0,0]|mktime", "1459821721")]
    [DataRow("[2147485547,11,31,23,59,60]|mktime", ": invalid gmtime representation")]
    [DataRow("[2147483647,0,1]|mktime", "67767976201996800")]
    public void Mktime_FieldsInAndOutOfRange_MatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("[2015,2,5,23,51,47,0,0]|strftime(\"%a %A %w %u %j\")", "\"Thu Thursday 4 4 064\"")]
    [DataRow("[2015,0,32,25,61,70,9,400]|strftime(\"%F %T %a %j\")", "\"2015-02-02 02:02:10 Mon 033\"")]
    [DataRow("[2015]|strftime(\"%F %a %j\")", "\"2014-12-31 Wed 365\"")]
    [DataRow("[2015,0,32,25,61,70,9,400]|strflocaltime(\"%F %T %a %j\")", "\"2015-02-02 02:02:10 Mon 033\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strftime(\"%H %S %Z %z|%s\")", "\"23 60 MST +0000|-1\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strflocaltime(\"%H %S %Z|%z|%s\")", "\"23 60 ||-1\"")]
    [DataRow("[2147485547,11,31,23,59,59]|strflocaltime(\"%H %S %Z|%z|%s\")", "\"23 59 ||-1\"")]
    [DataRow("[-2147481748,0,1,0,0,0]|strflocaltime(\"%s\")", "\"-67768040609715600\"")]
    [DataRow("1425599621|strftime(\"%z %Z %s\")", "\"+0000 GMT 1425624821\"")]
    [DataRow("1425599621|strflocaltime(\"%z %Z %s\")", "\"-0700 MST 1425599621\"")]
    [DataRow("1425599621|strftime(\"\")", "\"\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strflocaltime(\"%Z\")", ": strflocaltime/1: unknown system failure")]
    public void Strftime_FieldsOutOfRange_AreNormalisedAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("\"99999999999999999999\"|strptime(\"%s\")", ": date \"99999999999999999999\" does not match format \"%s\"")]
    [DataRow("\"67768036191676800\"|strptime(\"%s\")", ": date \"67768036191676800\" does not match format \"%s\"")]
    [DataRow("\"18446744073709551617\"|strptime(\"%s\")", "[1969,11,31,17,0,1,3,364]")]
    public void Strptime_SecondsSinceTheEpoch_WrapAsJqDoes(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Mountain, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("1436000000|localtime", "[2015,6,4,4,53,20,6,184]")]
    [DataRow("1436000000|strflocaltime(\"%F %T %z %Z %s\")", "\"2015-07-04 04:53:20 -0400 EDT 1436000000\"")]
    [DataRow("1420000000|strflocaltime(\"%F %T %z %Z %s\")", "\"2014-12-30 23:26:40 -0500 EST 1420000000\"")]
    [DataRow("[2015,2,8,1,59,59]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 01:59:59 EST 1425797999\"")]
    [DataRow("[2015,2,8,2,30,0]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 03:30:00 EDT 1425799800\"")]
    [DataRow("[2015,2,8,3,0,-1]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 01:59:59 EST 1425797999\"")]
    [DataRow("[2015,2,8,1,59,60]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 03:00:00 EDT 1425798000\"")]
    [DataRow("[2015,10,1,1,30,0]|strflocaltime(\"%F %T %Z %s\")", "\"2015-11-01 01:30:00 EDT 1446355800\"")]
    [DataRow("[2015,10,1,2,0,0]|strflocaltime(\"%F %T %Z %s\")", "\"2015-11-01 02:00:00 EST 1446361200\"")]
    [DataRow("0|strftime(\"%s\")|., ([2015,10,1,1,30,0]|strflocaltime(\"%F %T %Z %s\"))", "\"18000\"\n\"2015-11-01 01:30:00 EST 1446359400\"")]
    [DataRow("1436000000|strftime(\"%s %Z\")", "\"1436018000 GMT\"")]
    [DataRow("[12015,6,4,4,53,20]|strflocaltime(\"%F %T %Z %s\")", "\"12015-07-04 04:53:20 EDT 317005520000\"")]
    [DataRow("[2015,6,4,4,53,20]|strftime(\"%z %Z\")", "\"+0000 GMT\"")]
    [DataRow("\"1436000000\"|strptime(\"%s\")", "[2015,6,4,4,53,20,6,184]")]
    [DataRow("\"2016 53 5\"|strptime(\"%Y %W %w\")", "[2016,11,37,0,0,0,5,371]")]
    [DataRow("\"2015 53 6\"|strptime(\"%Y %U %w\")", "[2015,11,40,0,0,0,6,373]")]
    [DataRow("\"2015-03-05T23:51:47Z\"|strptime(\"%Y-%m-%dT%H:%M:%SZ\")", "[2015,2,5,23,51,47,4,63]")]
    [DataRow("\"2015-03-05T23:51:47Z\"|fromdate", "1425599507")]
    [DataRow("1425599621|todate", "\"2015-03-05T23:53:41Z\"")]
    [DataRow("-62135596801|todate", "\"0-12-31T23:59:59Z\"")]
    [DataRow("\"10:20\"|strptime(\"%H:%M\")|mktime", "-2209038000")]
    public void Run_UnderDaylightSavingTime_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.Eastern, JqDatePlatform.Linux));
    }

    [TestMethod]
    [DataRow("1425599621|localtime", "[2015,2,6,5,23,41,5,64]")]
    [DataRow("1425599621|strflocaltime(\"%FT%T%z %Z\")", "\"2015-03-06T05:23:41+0530 IST\"")]
    public void Run_InAZoneEastOfUtc_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.India, JqDatePlatform.Linux));
    }

    [TestMethod]
    public void Constructor_NullZone_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqCLibrary.For(JqDatePlatform.Linux, null!));
    }

    [TestMethod]
    [DataRow("1425599621|strflocaltime(\"%z %Z %s\")", "\"+0000 UTC 1425599621\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strftime(\"%Z\")", "\"UTC\"")]
    public void Strflocaltime_WithTzUnsetOnAUtcMachine_NamesTheZoneUtc(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, TimeZoneInfo.Utc, JqDatePlatform.Linux));
    }

    [TestMethod]
    public void Strftime_SecondsInAZoneAlwaysInDaylightTime_UsesTheStandardOffset()
    {
        TimeZoneInfo.AdjustmentRule wholeYear = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 1, 1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 23, 59, 59), 12, 31));
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone("XXX0YYY", TimeSpan.Zero, "XXX0YYY", "XXX", "YYY", [wholeYear]);

        Assert.AreEqual("\"15724800 GMT\"", DateProgramRunner.Run("15724800|strftime(\"%s %Z\")", zone, JqDatePlatform.Linux));
    }

    [TestMethod]
    public void TryUniversalAndTryLocal_NaNOrNoLong_Fail()
    {
        JqCLibrary library = JqCLibrary.For(JqDatePlatform.Linux, Mountain);

        Assert.IsFalse(library.TryUniversal(double.NaN, out _));
        Assert.IsFalse(library.TryLocal(double.NaN, out _));
        Assert.IsFalse(library.TryUniversal(double.NegativeInfinity, out _));
    }

    [TestMethod]
    public void MakeUniversalAndFormat_NullArguments_Throw()
    {
        JqCLibrary library = JqCLibrary.For(JqDatePlatform.Linux, Mountain);

        Assert.ThrowsExactly<ArgumentNullException>(() => library.MakeUniversal(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => library.FormatUniversal(null!, "%Y"));
        Assert.ThrowsExactly<ArgumentNullException>(() => library.FormatLocal(null!, "%Y"));
        Assert.ThrowsExactly<ArgumentNullException>(() => library.FormatUniversal(new JqBrokenDownTime(), null!));
    }
}
