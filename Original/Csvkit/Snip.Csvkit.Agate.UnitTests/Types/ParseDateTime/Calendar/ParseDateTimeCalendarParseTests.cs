using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's <c>Calendar.parse</c> (<c>__init__.py</c> lines 1778-1869) and
/// <c>parseDT</c> (lines 1730-1777) over the partial parses the other parts port. Every expected value
/// is read from the cited lines and the partial parse that takes the text; every case through
/// <c>Parse</c> also pins <c>parseDT</c>'s <c>datetime</c> and context. The source time is Monday
/// 15 July 2024 10:20:30; the clock (<c>time.localtime()</c>) reads 1 July 2024.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarParseTests
{
    private const int Year = ParseDateTimeContext.AccuracyYear;
    private const int Month = ParseDateTimeContext.AccuracyMonth;
    private const int Day = ParseDateTimeContext.AccuracyDay;
    private const int Hour = ParseDateTimeContext.AccuracyHour;
    private const int Minute = ParseDateTimeContext.AccuracyMinute;
    private const int Second = ParseDateTimeContext.AccuracySecond;

    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);

    /// <summary>
    /// <c>parse</c> lines 1833-1850: a numeric date is taken by <c>_partialParseDateStd</c> (the
    /// <c>CRE_DATE</c> ISO form and <c>parseDate</c>'s <c>m/d/y</c>, with a two-digit year in this century),
    /// a month name by <c>_partialParseDateStr</c>. Both keep the source's clock, weekday, year day and
    /// isdst, and give year, month and day accuracy (<c>hasDate</c>, not <c>hasTime</c>).
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01")]
    [DataRow("1/1/2015")]
    [DataRow("01/01/15")]
    [DataRow("Jan 1 2015")]
    [DataRow("1 January 2015")]
    public void Parse_Date_GivesTheDateAtTheSourceClock(string text)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);

        Assert.AreEqual(Source with { Year = 2015, Month = 1, Day = 1 }, value);
        Assert.AreEqual(Year | Month | Day, context.Accuracy);
        Assert.IsTrue(context.HasDate);
        Assert.IsFalse(context.HasTime);
    }

    /// <summary>
    /// <c>parse</c> lines 1833-1850: <c>12:30</c> and <c>12:30:45</c> fall through to
    /// <c>_partialParseTimeStd</c> (hour, minute and, given, second accuracy), <c>3pm</c> to
    /// <c>_partialParseMeridian</c> (hour accuracy). The date stays the source's.
    /// </summary>
    [TestMethod]
    [DataRow("12:30", 12, 30, 0, Hour | Minute)]
    [DataRow("3pm", 15, 0, 0, Hour)]
    [DataRow("12:30:45", 12, 30, 45, Hour | Minute | Second)]
    public void Parse_Time_GivesTheTimeOnTheSourceDate(string text, int hour, int minute, int second, int accuracy)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);

        Assert.AreEqual(Source with { Hour = hour, Minute = minute, Second = second }, value);
        Assert.AreEqual(accuracy, context.Accuracy);
        Assert.IsFalse(context.HasDate);
        Assert.IsTrue(context.HasTime);
    }

    /// <summary>
    /// <c>parse</c> lines 1833-1847: the loop runs again on what the date's partial parse leaves, so
    /// the time after it is parsed onto the date and the context has both (<c>dateTimeFlag</c> 3).
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01 12:30", 12, 30, 0, Year | Month | Day | Hour | Minute)]
    [DataRow("Jan 1 2015 3pm", 15, 0, 0, Year | Month | Day | Hour)]
    [DataRow("1/1/2015 12:30:45", 12, 30, 45, Year | Month | Day | Hour | Minute | Second)]
    public void Parse_DateAndTime_GivesBoth(string text, int hour, int minute, int second, int accuracy)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);

        Assert.AreEqual(Source with { Year = 2015, Month = 1, Day = 1, Hour = hour, Minute = minute, Second = second }, value);
        Assert.AreEqual(accuracy, context.Accuracy);
        Assert.AreEqual(3, context.DateTimeFlag);
    }

    /// <summary>
    /// <c>parse</c> lines 1833-1847: <c>tomorrow</c> is <c>_partialParseDayStr</c>'s, the next day at
    /// <c>StartHour</c> 9; <c>3 days ago</c> is <c>_partialParseModifier</c>'s, which parses
    /// <c>-3.0 days</c> through this parse (<c>_evalModifier</c> lines 985-1003) and keeps the clock.
    /// Both come back through <c>datetime.timetuple()</c>, isdst -1, with day accuracy.
    /// </summary>
    [TestMethod]
    [DataRow("tomorrow", 16, 9, 0, 0, 1, 198)]
    [DataRow("3 days ago", 12, 10, 20, 30, 4, 194)]
    public void Parse_RelativePhrase_MovesTheSourceDay(string text, int day, int hour, int minute, int second, int weekDay, int yearDay)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);

        Assert.AreEqual(new PythonStructTime(2024, 7, day, hour, minute, second, weekDay, yearDay, -1), value);
        Assert.AreEqual(Day, context.Accuracy);
    }

    /// <summary>
    /// <c>parse</c> lines 1848-1850: text no partial parse takes ends the loop and leaves the source
    /// time with an empty context (<c>dateTimeFlag</c> 0); so does empty text, which never enters it.
    /// </summary>
    [TestMethod]
    [DataRow("hello")]
    [DataRow("")]
    [DataRow("   ")]
    public void Parse_TextItDoesNotParse_LeavesTheSource(string text)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);

        Assert.AreEqual(Source, value);
        Assert.AreEqual(0, context.Accuracy);
        Assert.AreEqual(0, context.DateTimeFlag);
    }

    /// <summary>
    /// <c>parse</c> lines 1814-1816: a full stop after a word before a space is dropped and a quote
    /// against a word is spaced off, so <c>Jan. 1 2015</c> and <c>'tomorrow'</c> parse as without them;
    /// line 1830 lowers the text.
    /// </summary>
    [TestMethod]
    [DataRow("Jan. 1 2015", "jan 1 2015")]
    [DataRow("'tomorrow'", "tomorrow")]
    [DataRow("\"3PM\"", "3pm")]
    [DataRow("1/1/2015 'noon'", "1/1/2015 noon")]
    public void Parse_FullStopsAndQuotes_AreRemovedFirst(string text, string plain)
    {
        (PythonStructTime value, ParseDateTimeContext context) = Parse(text);
        (PythonStructTime plainValue, ParseDateTimeContext plainContext) = Parse(plain);

        Assert.AreEqual(plainValue, value);
        Assert.AreEqual(plainContext.Accuracy, context.Accuracy);
        Assert.AreNotEqual(0, context.Accuracy);
    }

    /// <summary>Lines 1826-1827: with no source time the base is <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void Parse_NoSourceTime_StartsFromTheLocalTime()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        (PythonStructTime value, ParseDateTimeContext context) = calendar.Parse("hello", null);

        Assert.AreEqual(PythonStructTime.LocalTime(Clock), value);
        Assert.AreEqual(0, context.Accuracy);
    }

    /// <summary>
    /// Lines 1829 and 1866: each parse opens its own context, so one parse's accuracy does not reach
    /// the next, and outside a parse no context is left open.
    /// </summary>
    [TestMethod]
    public void Parse_TwoParses_EachHasItsOwnContext()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        ParseDateTimeContext first = calendar.Parse("3pm", Source).Context;
        ParseDateTimeContext second = calendar.Parse("tomorrow", Source).Context;

        Assert.AreEqual(Hour, first.Accuracy);
        Assert.AreEqual(Day, second.Accuracy);
        Assert.AreEqual("RuntimeError", Assert.ThrowsExactly<PythonException>(() => calendar.CurrentContext).TypeName);
    }

    /// <summary>
    /// <c>parseDT</c> line 1775: <c>datetime.datetime(*time_struct[:6])</c> of what <c>parse</c> gives,
    /// naive (<c>tzinfo</c> None), with the same context.
    /// </summary>
    [TestMethod]
    [DataRow("Jan 1 2015 3pm", 2015, 1, 1, 15, 0, 0, 3)]
    [DataRow("12:30:45", 2024, 7, 15, 12, 30, 45, 2)]
    [DataRow("2015-01-01", 2015, 1, 1, 10, 20, 30, 1)]
    [DataRow("hello", 2024, 7, 15, 10, 20, 30, 0)]
    public void ParseDT_Text_GivesTheDateTimeAndContext(string text, int year, int month, int day, int hour, int minute, int second, int flag)
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        (DateTime value, ParseDateTimeContext context) = calendar.ParseDT(text, Source);

        Assert.AreEqual(new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified), value);
        Assert.AreEqual(DateTimeKind.Unspecified, value.Kind);
        Assert.AreEqual(flag, context.DateTimeFlag);
    }

    /// <summary>
    /// <c>parseDT</c> line 1756: a <c>datetime</c> source is read through its <c>timetuple()</c>, as
    /// agate passes <c>ZERO_DT</c>, 0001-01-01 00:00.
    /// </summary>
    [TestMethod]
    public void ParseDT_DateTimeSource_ParsesFromIt()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        (DateTime value, ParseDateTimeContext context) = calendar.ParseDT("3pm", new DateTime(1, 1, 1));

        Assert.AreEqual(new DateTime(1, 1, 1, 15, 0, 0), value);
        Assert.AreEqual(Hour, context.Accuracy);
    }

    /// <summary><c>parseDT</c> with no source: <c>parse</c> starts from <c>time.localtime()</c> (line 1827).</summary>
    [TestMethod]
    public void ParseDT_NoSource_StartsFromTheLocalTime()
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        PythonStructTime now = PythonStructTime.LocalTime(Clock);

        (DateTime value, _) = calendar.ParseDT("hello");

        Assert.AreEqual(new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second), value);
    }

    /// <summary>
    /// <c>parseDT</c> line 1775: a time <c>datetime</c> rejects, year 0 here, raises its
    /// <c>ValueError</c>.
    /// </summary>
    [TestMethod]
    public void ParseDT_TimeOutOfRange_RaisesValueError()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => calendar.ParseDT("hello", Source with { Year = 0 }));

        Assert.AreEqual("ValueError", error.TypeName);
    }

    /// <summary><c>parse</c> takes text; <see langword="null"/> is refused.</summary>
    [TestMethod]
    public void Parse_NullText_ThrowsArgumentNullException()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        Assert.ThrowsExactly<ArgumentNullException>(() => calendar.Parse(null!, Source));
    }

    /// <summary>
    /// Parses <paramref name="text"/> from <see cref="Source"/> and checks that <c>parseDT</c> (line
    /// 1775) gives the same time as a <c>datetime</c> and the same accuracy, so each case pins both.
    /// </summary>
    private static (PythonStructTime Value, ParseDateTimeContext Context) Parse(string text)
    {
        (PythonStructTime value, ParseDateTimeContext context) = NewCalendar().Parse(text, Source);
        (DateTime dateTime, ParseDateTimeContext dateTimeContext) = NewCalendar().ParseDT(text, Source);
        Assert.AreEqual(new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, value.Second), dateTime);
        Assert.AreEqual(context.Accuracy, dateTimeContext.Accuracy);
        return (value, context);
    }

    private static ParseDateTimeCalendar NewCalendar() =>
        new(new ParseDateTimeConstants(Clock), ParseDateTimeCalendar.VersionContextStyle);
}
