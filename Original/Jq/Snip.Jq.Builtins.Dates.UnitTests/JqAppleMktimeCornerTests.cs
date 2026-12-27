namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// Three corners of Apple's <c>mktime</c> (ADR-0211): a skipped hour whose seconds are out of range, one before 1970,
/// and a time skipped by a change of standard offset. <c>DateBuiltins_OfTimesClocksSkip_MatchesJqOnMacOS</c> compares
/// them with jq in real zones; these tests pin them on every operating system.
/// </summary>
[TestClass]
public sealed class JqAppleMktimeCornerTests
{
    [TestMethod]
    [DataRow("[2015,2,8,2,59,60]", "2015-03-08 03:00:00 EDT 1425798000")]
    [DataRow("[2015,2,8,2,0,-1]", "2015-03-08 01:59:59 EST 1425797999")]
    [DataRow("[2015,2,8,2,30,60]", "2015-03-08 03:31:00 EDT 1425799860")]
    [DataRow("[1960,2,13,2,30,0]", "1960-03-13 03:30:00 EDT -309371400")]
    public void Strflocaltime_HourClocksSkipWithSecondsOutOfRangeOrBefore1970_IsAnHourLater(string input, string expected)
    {
        Assert.AreEqual($"\"{expected}\"", Run(input, FixedClock.Eastern));
    }

    [TestMethod]
    public void Strflocaltime_TimeSkippedByAChangeOfStandardOffset_Fails()
    {
        TimeZoneInfo.TransitionTime newYear = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1), 1, 1);
        TimeZoneInfo.TransitionTime yearEnd = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1), 12, 31);
        TimeZoneInfo zone = TimeZoneInfo.CreateCustomTimeZone(
            "Moved",
            TimeSpan.Zero,
            "Moved",
            "NEW",
            "NEW",
            [TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, new DateTime(2014, 12, 31), TimeSpan.Zero, newYear, yearEnd, TimeSpan.FromHours(-3))]);

        Assert.AreEqual("\"2014-12-31 22:30:00 NEW -1\"", Run("[2014,11,31,22,30,0]", zone));
    }

    private static string Run(string input, TimeZoneInfo zone)
    {
        return DateProgramRunner.Run($"{input}|strflocaltime(\"%F %T %Z %s\")", zone, JqDatePlatform.MacOS);
    }
}
