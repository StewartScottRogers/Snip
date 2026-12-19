namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>strflocaltime/1</c> against jq-1.8.2 on Windows in Arizona and under <c>TZ=EST5EDT</c>: the fields go through
/// the runtime's <c>mktime</c>, which normalises them from 1970-01-01T00:00:00Z to 3001-01-19T07:59:59Z and leaves
/// them as they were outside it.
/// </summary>
[TestClass]
public sealed class JqStrflocaltimeBuiltinTests
{
    [TestMethod]
    [DataRow("1425599621|strflocaltime(\"%Y-%m-%dT%H:%M:%S %Z %z\")", "\"2015-03-05T16:53:41 US Mountain Standard Time -0700\"")]
    [DataRow("1425599621|strflocaltime(\"%c %Z\")", "\"3/5/2015 4:53:41 PM US Mountain Standard Time\"")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strflocaltime(\"%H %z\")", "\"00 -0700\"")]
    [DataRow("[2015,0,32,0,0,0,0,0]|strflocaltime(\"%F %A %j\")", "\"2015-02-01 Sunday 032\"")]
    [DataRow("[2015,0,32,25,61,70,9,400]|strflocaltime(\"%F %T %A %j\")", "\"2015-02-02 02:02:10 Monday 033\"")]
    [DataRow("[2015,0,1]|strflocaltime(\"%c\")", "\"1/1/2015 12:00:00 AM\"")]
    [DataRow("[1970,0,1,6,59,59]|strflocaltime(\"%c\")", "\"1/1/1970 6:59:59 AM\"")]
    [DataRow("[1969,11,31,17,0,0]|strflocaltime(\"%c\")", "\"12/31/1969 5:00:00 PM\"")]
    [DataRow("[1969,11,31,16,59,59,0,0]|strflocaltime(\"%c %A\")", "\"12/31/1969 4:59:59 PM Sunday\"")]
    [DataRow("[1969,11,31,16,0,0,0,0]|strflocaltime(\"%c %A\")", "\"12/31/1969 4:00:00 PM Sunday\"")]
    [DataRow("[1960,0,1,0,0,0,0,0]|strflocaltime(\"%A %j %Y\")", "\"Sunday 001 1960\"")]
    [DataRow("[3001,0,1,0,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/1/3001 12:00:00 AM Thursday\"")]
    [DataRow("[3001,0,19,0,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/19/3001 12:00:00 AM Monday\"")]
    [DataRow("[3001,0,19,8,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/19/3001 8:00:00 AM Sunday\"")]
    [DataRow("[3001,0,20,0,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/20/3001 12:00:00 AM Sunday\"")]
    [DataRow("[3002,-12,1,0,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/1/3001 12:00:00 AM Thursday\"")]
    [DataRow("[3002,0,1,0,0,0,0,0]|strflocaltime(\"%c %A\")", "\"1/1/3002 12:00:00 AM Sunday\"")]
    [DataRow("[1960,0,1,0,0,0,9,0]|strflocaltime(\"%A\")", ": strflocaltime/1: unknown system failure")]
    [DataRow("[3001,0,20,0,0,0,9,0]|strflocaltime(\"%c %A\")", ": strflocaltime/1: unknown system failure")]
    [DataRow("[3003,-24,1,0,0,0,0,0]|strflocaltime(\"%c %A\")", ": strflocaltime/1: unknown system failure")]
    [DataRow("[1968,24,1,0,0,0,0,0]|strflocaltime(\"%c %A\")", ": strflocaltime/1: unknown system failure")]
    [DataRow("[2015,2,5,0,0,0,0,0]|strflocaltime(\"%d%\")", ": strflocaltime/1: unknown system failure")]
    [DataRow("\"x\"|strflocaltime(\"%c\")", ": strflocaltime/1 requires parsed datetime inputs")]
    [DataRow("[\"x\"]|strflocaltime(\"%c\")", ": strflocaltime/1 requires parsed datetime inputs")]
    [DataRow("1|strflocaltime(1)", ": strflocaltime/1 requires a string format")]
    [DataRow("-1|strflocaltime(\"%H\")", ": error converting number of seconds since epoch to datetime")]
    public void Invoke_InArizona_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("1436000000|strflocaltime(\"%c %z %Z\")", "\"7/4/2015 4:53:20 AM -0400 EDT\"")]
    [DataRow("1425599621|strflocaltime(\"%c %z %Z\")", "\"3/5/2015 6:53:41 PM -0500 EST\"")]
    [DataRow("[2015,6,4,4,53,20,0,0]|strflocaltime(\"%c %z %Z %A %j\")", "\"7/4/2015 4:53:20 AM -0400 EDT Saturday 185\"")]
    public void Invoke_UnderDaylightSavingTime_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.Eastern));
    }

    [TestMethod]
    [DataRow("1|strftime(\"%z %Z\")", "\"+0530 IST\"")]
    [DataRow("1|strflocaltime(\"%c %z %Z\")", "\"1/1/1970 5:30:01 AM +0530 IST\"")]
    [DataRow("1|localtime", "[1970,0,1,5,30,1,4,0]")]
    public void Invoke_ZoneEastOfUtc_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program, FixedClock.India));
    }

    [TestMethod]
    public void Invoke_FieldsFarOutsideTheRuntimesRange_AreLeftAsTheyWere()
    {
        Assert.AreEqual("\"1/1/1969 12:00:00 AM\"", DateProgramRunner.Run("[1969,0,1,0,0,0,0,0]|strflocaltime(\"%c\")"));
    }
}
