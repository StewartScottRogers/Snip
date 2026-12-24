using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>gmtime</c>, <c>localtime</c>, <c>mktime</c> and the time zones of <c>strftime</c> and <c>strflocaltime</c> as
/// jq-1.8.2's macOS builds answer, measured on macOS 26 with <c>TZ</c> set to <c>MST7</c> and
/// <c>EST5EDT,M3.2.0,M11.1.0</c> (ADR-0211).
/// </summary>
[TestClass]
public sealed class JqAppleCLibraryTests
{
    /// <summary>The zone the library builds from <c>TZ=MST7</c>.</summary>
    private static readonly TimeZoneInfo Mountain = TimeZoneInfo.CreateCustomTimeZone("MST7", TimeSpan.FromHours(-7), "MST7", "MST");

    /// <summary>The zone the library builds from <c>TZ=EST5EDT,M3.2.0,M11.1.0</c>, whose daylight saving time starts in 1970.</summary>
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.CreateCustomTimeZone(
        "EST5EDT",
        TimeSpan.FromHours(-5),
        "EST5EDT",
        "EST",
        "EDT",
        [
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                new DateTime(1970, 1, 1),
                DateTime.MaxValue.Date,
                TimeSpan.FromHours(1),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 2, DayOfWeek.Sunday),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1, DayOfWeek.Sunday)),
        ]);

    [TestMethod]
    [DataRow("\"x\"|gmtime", ": gmtime() requires numeric inputs")]
    [DataRow("\"x\"|localtime", ": localtime() requires numeric inputs")]
    [DataRow("-1|gmtime", "[1969,11,31,23,59,59,3,364]")]
    [DataRow("253402300800|gmtime", "[10000,0,1,0,0,0,6,0]")]
    [DataRow("67768036191676800|gmtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("-1|localtime", "[1969,11,31,16,59,59,3,364]")]
    [DataRow("67768036191676799|localtime", "[-2147481749,11,31,17,0,0,3,364]")]
    [DataRow("-67768040609740800|localtime", ": error converting number of seconds since epoch to datetime")]
    [DataRow("1e20|localtime", ": error converting number of seconds since epoch to datetime")]
    public void Run_SecondsSinceTheEpoch_HaveAnyYearThatFitsAnInt(string program, string expected)
    {
        Assert.AreEqual(expected, Run(program));
    }

    [TestMethod]
    [DataRow("[1900,0,1]|mktime", "-2208988800")]
    [DataRow("[1899,11,31]|mktime", ": invalid gmtime representation")]
    [DataRow("[]|mktime", ": invalid gmtime representation")]
    [DataRow("[1969,11,31,23,59,59]|mktime", ": invalid gmtime representation")]
    [DataRow("[1969,11,31,23,59,58]|mktime", ": mktime not supported on this platform")]
    [DataRow("[1969,11,31,23,59,57]|mktime", "-3")]
    [DataRow("[2015,14,35,25,61,61,0,0]|mktime", "1459821721")]
    [DataRow("[2147485547,11,31,23,59,60]|mktime", "67768036191590400")]
    public void Mktime_YearsBefore1900_AreRefused(string program, string expected)
    {
        Assert.AreEqual(expected, Run(program));
    }

    [TestMethod]
    [DataRow("1425599621|strftime(\"%z %Z %s\")", "\"+0000 UTC 1425599621\"")]
    [DataRow("1425599621|strflocaltime(\"%z %Z %s\")", "\"-0700 MST 1425599621\"")]
    [DataRow("[2015,0,32,25,61,70,9,400]|strftime(\"%F %T %a %j\")", "\"2015-02-02 02:02:10 Mon 033\"")]
    [DataRow("[1899,11,1,0,0,0,2,0]|strftime(\"%Y %m %a %Z %s\")", "\"1899 12 Tue UTC -1\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strflocaltime(\"%Z\")", "\"MST\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strflocaltime(\"%H %S|%Z|%z|%s\")", "\"00 00|MST|-0700|67768036191615600\"")]
    [DataRow("[2147485547,11,31,23,59,60]|strftime(\"%H %S %Z %z|%s\")", "\"00 00 UTC +0000|67768036191590400\"")]
    [DataRow("[2147485547,11,31,23,59,59]|strflocaltime(\"%H %S %Z|%z|%s\")", "\"23 59 MST|-0700|67768036191701999\"")]
    [DataRow("-2208963601|strflocaltime(\"%F %T|%Z|%z|%s\")", "\"1899-12-31 23:59:59|MST|-0700|-1\"")]
    public void Strftime_UtcFields_AreFormattedWithTheZoneSetToUtc(string program, string expected)
    {
        Assert.AreEqual(expected, Run(program));
    }

    [TestMethod]
    [DataRow("1436000000|strflocaltime(\"%F %T %z %Z %s\")", "\"2015-07-04 04:53:20 -0400 EDT 1436000000\"")]
    [DataRow("1420000000|strflocaltime(\"%F %T %z %Z %s\")", "\"2014-12-30 23:26:40 -0500 EST 1420000000\"")]
    [DataRow("[2015,2,8,2,30,0]|strflocaltime(\"%F %T|%Z|%s\")", "\"2015-03-08 03:30:00|EDT|1425799800\"")]
    [DataRow("[1950,2,12,2,30,0]|strflocaltime(\"%F %T|%Z|%s\")", "\"1950-03-12 02:30:00|EST|-625077000\"")]
    [DataRow("[1951,2,11,2,30,1]|strflocaltime(\"%F %T|%Z|%s\")", "\"1951-03-11 02:30:01|EST|-593627399\"")]
    [DataRow("[2015,2,8,3,0,-1]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 01:59:59 EST 1425797999\"")]
    [DataRow("[2015,2,8,1,59,60]|strflocaltime(\"%F %T %Z %s\")", "\"2015-03-08 03:00:00 EDT 1425798000\"")]
    [DataRow("[2015,10,1,1,30,0]|strflocaltime(\"%F %T %Z %s\")", "\"2015-11-01 01:30:00 EST 1446359400\"")]
    [DataRow("[2015,10,1,2,0,0]|strflocaltime(\"%F %T %Z %s\")", "\"2015-11-01 02:00:00 EST 1446361200\"")]
    public void Strflocaltime_UnderDaylightSavingTime_MovesTheHourClocksSkipAnHourLater(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, Eastern, JqDatePlatform.MacOS));
    }

    [TestMethod]
    [DataRow("gmtime", JqDatePlatform.MacOS, "[1970,0,1,0,0,null,4,0]")]
    [DataRow("localtime", JqDatePlatform.MacOS, "[1969,11,31,17,0,null,3,364]")]
    [DataRow("gmtime", JqDatePlatform.MacOSX64, ": error converting number of seconds since epoch to datetime")]
    [DataRow("localtime", JqDatePlatform.MacOSX64, ": error converting number of seconds since epoch to datetime")]
    public void Run_NaN_IsTheEpochOnAppleSiliconOnly(string builtin, JqDatePlatform platform, string expected)
    {
        JqCLibrary library = JqCLibrary.For(platform, Mountain);
        IJqBuiltin converter = builtin == "gmtime" ? new JqGmtimeBuiltin(library) : new JqLocaltimeBuiltin(library);
        string answer;
        try
        {
            answer = JqValueDumper.Dump(converter.Invoke(new JqNumber(double.NaN), []), new JqDumpOptions { Pretty = false });
        }
        catch (JqError error)
        {
            answer = ": " + error.Message;
        }

        Assert.AreEqual(expected, answer);
    }

    [TestMethod]
    public void ToLocal_NullTime_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqAppleCLibrary(Mountain, isNaNZero: true).ToLocal(null!, 0));
    }

    [TestMethod]
    public void MakeUniversalAndFormat_NullTime_Throw()
    {
        JqAppleCLibrary library = new(Mountain, isNaNZero: true);

        Assert.ThrowsExactly<ArgumentNullException>(() => library.MakeUniversal(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => library.FormatUniversal(null!, "%Y"));
        Assert.ThrowsExactly<ArgumentNullException>(() => library.FormatLocal(null!, "%Y"));
    }

    private static string Run(string program) => DateProgramRunner.Run(program, Mountain, JqDatePlatform.MacOS);
}
