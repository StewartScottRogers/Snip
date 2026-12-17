using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's time parsing (<c>__init__.py</c>): <c>_evalTimeStr</c>, <c>_evalMeridian</c>
/// and <c>_evalTimeStd</c> (lines 1180-1261) and <c>_partialParseTimeStr</c>, <c>_partialParseMeridian</c>
/// and <c>_partialParseTimeStd</c> (lines 1605-1729): the remaining text, the time and the context.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarTimesTests
{
    private const int Hour = ParseDateTimeContext.AccuracyHour;
    private const int HourMinute = ParseDateTimeContext.AccuracyHour | ParseDateTimeContext.AccuracyMinute;
    private const int HourMinuteSecond = HourMinute | ParseDateTimeContext.AccuracySecond;

    private static readonly PythonStructTime Source = new(2024, 1, 15, 8, 5, 9, 0, 15, 0);

    /// <summary>Lines 1706-1729 and 1238-1261: <c>CRE_TIMEHMS</c> times, the text around them joined by a space, and hour 24 read as 0.</summary>
    [TestMethod]
    [DataRow("12:30", " ", 12, 30, 0, HourMinute)]
    [DataRow("12:30:45", " ", 12, 30, 45, HourMinuteSecond)]
    [DataRow("at 12:30:45 today", "at   today", 12, 30, 45, HourMinuteSecond)]
    [DataRow("1230 then", "  then", 12, 30, 0, HourMinute)]
    [DataRow("12:30:45.75", " ", 12, 30, 45, HourMinuteSecond)]
    [DataRow("24:00", " ", 0, 0, 0, HourMinute)]
    [DataRow("3:15 a.m.", "  a.m.", 3, 15, 0, HourMinute)]
    public void PartialParseTimeStd_Clock_SetsTheTime(string text, string remaining, int hour, int minute, int second, int accuracy)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStd(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)(Source with { Hour = hour, Minute = minute, Second = second }), true), result);
        Assert.AreEqual(accuracy, context.Accuracy);
    }

    /// <summary>Lines 1256-1259: a matched clock past 23:59:59 leaves the source time as it is and adds no accuracy.</summary>
    [TestMethod]
    [DataRow("25:30")]
    [DataRow("12:60")]
    [DataRow("12:30:60")]
    public void PartialParseTimeStd_InvalidClock_KeepsTheSourceTime(string text)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStd(text, Source));

        Assert.AreEqual((" ", (PythonStructTime?)Source, true), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1706 and 1729: text without <c>HH:MM</c> does not match and comes back as it is.</summary>
    [TestMethod]
    [DataRow("3pm")]
    [DataRow("noon")]
    [DataRow("midnight")]
    public void PartialParseTimeStd_NoClock_DoesNotMatch(string text)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStd(text, null));

        Assert.AreEqual((text, (PythonStructTime?)null, false), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>
    /// Lines 1661-1686 and 1199-1236: <c>CRE_TIMEHMS2</c> times with their meridian. In <c>3:15 a.m.</c>
    /// the alternative <c>a\.m\.</c> fails the closing <c>\b</c>, so the meridian is <c>a</c> and <c>.m.</c> remains.
    /// </summary>
    [TestMethod]
    [DataRow("3pm", " ", 15, 0, 0, Hour)]
    [DataRow("3:15 a.m.", " .m.", 3, 15, 0, HourMinute)]
    [DataRow("at 3 PM", "at ", 15, 0, 0, Hour)]
    [DataRow("12:30:45 pm", " ", 12, 30, 45, HourMinuteSecond)]
    [DataRow("12am", " ", 0, 0, 0, Hour)]
    [DataRow("24am", " ", 0, 0, 0, Hour)]
    [DataRow("13pm", " ", 13, 0, 0, Hour)]
    public void PartialParseMeridian_Clock_SetsTheTime(string text, string remaining, int hour, int minute, int second, int accuracy)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseMeridian(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)(Source with { Hour = hour, Minute = minute, Second = second }), true), result);
        Assert.AreEqual(accuracy, context.Accuracy);
    }

    /// <summary>Lines 1232-1234: a matched hour that is still 24 or more after the meridian leaves the source time as it is.</summary>
    [TestMethod]
    public void PartialParseMeridian_InvalidHour_KeepsTheSourceTime()
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseMeridian("25pm", Source));

        Assert.AreEqual((" ", (PythonStructTime?)Source, true), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1661 and 1686: text without a meridian does not match and comes back as it is.</summary>
    [TestMethod]
    [DataRow("12:30")]
    [DataRow("12:30:45")]
    [DataRow("noon")]
    [DataRow("midnight")]
    public void PartialParseMeridian_NoMeridian_DoesNotMatch(string text)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseMeridian(text, Source));

        Assert.AreEqual((text, (PythonStructTime?)Source, false), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1623-1641 and 1180-1197: a <c>re_sources</c> word takes its time of day and adds <c>ACU_HALFDAY</c>.</summary>
    [TestMethod]
    [DataRow("noon", "", 12)]
    [DataRow("midnight", "", 0)]
    [DataRow("lunch at noon", "  at noon", 12)]
    [DataRow("by eod", "by  ", 17)]
    public void PartialParseTimeStr_SourceWord_SetsItsTime(string text, string remaining, int hour)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStr(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)(Source with { Hour = hour, Minute = 0, Second = 0 }), true), result);
        Assert.AreEqual(ParseDateTimeContext.AccuracyHalfDay, context.Accuracy);
    }

    /// <summary>Lines 1185 and 1060-1061: with no source time, <c>midnight</c> is the local date at 00:00:00.</summary>
    [TestMethod]
    public void PartialParseTimeStr_NoSourceTime_StartsFromLocalTime()
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, _) =
            Run(calendar => calendar.PartialParseTimeStr("midnight", null));

        Assert.AreEqual((string.Empty, (PythonStructTime?)new PythonStructTime(2024, 7, 1, 0, 0, 0, 0, 183, 1), true), result);
    }

    /// <summary>Lines 1192-1196: <c>Noon</c> matches <c>CRE_TIME</c> without case, but <c>getSource</c>'s lookup has case, so only the accuracy changes.</summary>
    [TestMethod]
    public void PartialParseTimeStr_SourceWordInOtherCase_KeepsTheSourceTime()
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStr("Noon", Source));

        Assert.AreEqual((string.Empty, (PythonStructTime?)Source, true), result);
        Assert.AreEqual(ParseDateTimeContext.AccuracyHalfDay, context.Accuracy);
    }

    /// <summary>Lines 1624 and 1187-1188: the whole text <c>now</c> or <c>right now</c> keeps the source time and adds <c>ACU_NOW</c>.</summary>
    [TestMethod]
    [DataRow("now")]
    [DataRow("right now")]
    public void PartialParseTimeStr_Now_AddsNowAccuracy(string text)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStr(text, Source));

        Assert.AreEqual((string.Empty, (PythonStructTime?)Source, true), result);
        Assert.AreEqual(ParseDateTimeContext.AccuracyNow, context.Accuracy);
    }

    /// <summary>Lines 1623-1641: text with no whole <c>re_sources</c> word, and <c>now</c> that is not the whole text, do not match.</summary>
    [TestMethod]
    [DataRow("12:30")]
    [DataRow("3pm")]
    [DataRow("noonday")]
    [DataRow("now ")]
    public void PartialParseTimeStr_NoTimeWord_DoesNotMatch(string text)
    {
        ((string Remaining, PythonStructTime? Time, bool Matched) result, ParseDateTimeContext context) =
            Run(calendar => calendar.PartialParseTimeStr(text, Source));

        Assert.AreEqual((text, (PythonStructTime?)Source, false), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1209 and 1249: text the clock pattern does not match keeps the source time's clock, which passes validation.</summary>
    [TestMethod]
    public void EvalMeridianAndEvalTimeStd_NoClock_ReturnTheSourceTime()
    {
        ((PythonStructTime Meridian, PythonStructTime Std) result, ParseDateTimeContext context) =
            Run(calendar => (calendar.EvalMeridian("noon", Source), calendar.EvalTimeStd("noon", Source)));

        Assert.AreEqual((Source, Source), result);
        Assert.AreEqual(0, context.Accuracy);
    }

    private static (T Result, ParseDateTimeContext Context) Run<T>(Func<ParseDateTimeCalendar, T> parse)
    {
        PythonStructTimeTests.FixedTimeProvider clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));
        ParseDateTimeCalendar calendar = new(new ParseDateTimeConstants(clock), ParseDateTimeCalendar.VersionContextStyle);
        return calendar.RunInContext(context => (parse(calendar), context));
    }
}
