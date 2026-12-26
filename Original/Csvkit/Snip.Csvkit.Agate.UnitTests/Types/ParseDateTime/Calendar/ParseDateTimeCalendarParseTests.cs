using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's <c>Calendar.parseDT</c> (lines 1730-1777) and <c>Calendar.parse</c>
/// (1778-1869) over the ported <c>_partialParse*</c> methods. Every expected value is read from the
/// cited lines. The source time is Monday 15 July 2024 10:20:30; the clock reads Monday 1 July 2024
/// 11:00:00 local time.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarParseTests
{
    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);

    /// <summary>
    /// Numeric dates go to <c>_partialParseDateStd</c> (line 1843) and <c>parseDate</c> (lines
    /// 297-389): the date changes, the source's time stays, and only date accuracy is set. A two-digit
    /// year below <c>BirthdayEpoch</c> 50 is read in the 2000s (lines 370-373).
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01")]
    [DataRow("1/1/2015")]
    [DataRow("01/01/15")]
    public void ParseDT_NumericDate_SetsTheDateOnly(string text) =>
        AssertParsed(text, new DateTime(2015, 1, 1, 10, 20, 30), hasDate: true, hasTime: false);

    /// <summary>
    /// Month-name dates go to <c>_partialParseDateStr</c> (line 1842) and <c>parseDateText</c>
    /// (lines 391-436): the date changes and the source's time stays.
    /// </summary>
    [TestMethod]
    [DataRow("Jan 1 2015")]
    [DataRow("1 January 2015")]
    public void ParseDT_MonthNameDate_SetsTheDateOnly(string text) =>
        AssertParsed(text, new DateTime(2015, 1, 1, 10, 20, 30), hasDate: true, hasTime: false);

    /// <summary>
    /// Times go to <c>_partialParseMeridian</c> and <c>_partialParseTimeStd</c> (lines 1846-1847): the
    /// source's date stays, and only time accuracy is set.
    /// </summary>
    [TestMethod]
    [DataRow("12:30", 12, 30, 0)]
    [DataRow("3pm", 15, 0, 0)]
    [DataRow("12:30:45", 12, 30, 45)]
    public void ParseDT_Time_SetsTheTimeOnly(string text, int hour, int minute, int second) =>
        AssertParsed(text, new DateTime(2024, 7, 15, hour, minute, second), hasDate: false, hasTime: true);

    /// <summary>
    /// A date and a time: <c>_partialParseDateStr</c> takes the date and leaves the time (lines
    /// 1449-1477), and the loop (lines 1837-1856) runs again on what is left.
    /// </summary>
    [TestMethod]
    [DataRow("Jan 1 2015 12:30")]
    [DataRow("2015-01-01 12:30")]
    public void ParseDT_DateAndTime_SetsBoth(string text) =>
        AssertParsed(text, new DateTime(2015, 1, 1, 12, 30, 0), hasDate: true, hasTime: true);

    /// <summary>
    /// Relative phrases: <c>tomorrow</c> is <c>_evalDayStr</c>'s next day at <c>StartHour</c> 9; <c>3 days
    /// ago</c> is <c>_partialParseUnits</c>'s three days back, at the source's time.
    /// </summary>
    [TestMethod]
    public void ParseDT_RelativePhrase_MovesFromTheSource()
    {
        AssertParsed("tomorrow", new DateTime(2024, 7, 16, 9, 0, 0), hasDate: true, hasTime: false);
        AssertParsed("3 days ago", new DateTime(2024, 7, 12, 10, 20, 30), hasDate: true, hasTime: false);
    }

    /// <summary>
    /// Text no <c>_partialParse*</c> matches empties <c>s</c> (lines 1853-1855) and leaves the source
    /// and an empty context; with no source, the source is <c>time.localtime()</c> (line 1830).
    /// </summary>
    [TestMethod]
    public void Parse_TextItDoesNotParse_LeavesTheSource()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        (PythonStructTime value, ParseDateTimeContext context) = calendar.Parse("hello world", Source);
        (PythonStructTime withoutSource, ParseDateTimeContext emptyContext) = calendar.Parse(string.Empty);

        Assert.AreEqual(Source, value);
        Assert.AreEqual(0, context.Accuracy);
        Assert.AreEqual(new PythonStructTime(2024, 7, 1, 12, 0, 0, 0, 183, 1), withoutSource);
        Assert.AreEqual(0, emptyContext.DateTimeFlag);
    }

    /// <summary>
    /// Lines 1817-1819: a full stop after a word is dropped and quotes become spaces before parsing,
    /// so <c>'Jan. 1 2015'</c> and <c>"3pm"</c> parse as their bare text.
    /// </summary>
    [TestMethod]
    public void ParseDT_FullStopAndQuotes_AreDroppedFirst()
    {
        AssertParsed("Jan. 1 2015", new DateTime(2015, 1, 1, 10, 20, 30), hasDate: true, hasTime: false);
        AssertParsed("\"3pm\"", new DateTime(2024, 7, 15, 15, 0, 0), hasDate: false, hasTime: true);
        AssertParsed("'3pm' ", new DateTime(2024, 7, 15, 15, 0, 0), hasDate: false, hasTime: true);
    }

    /// <summary>
    /// <c>_evalModifier</c> calls <c>self.parse</c> (ADR-0118) through the real parse: <c>next noon</c>
    /// is tomorrow at noon (lines 952-966), <c>eod friday</c> the end of this Friday (lines 897-903).
    /// </summary>
    [TestMethod]
    public void ParseDT_ModifierWithNestedParse_UsesTheRealParse()
    {
        AssertParsed("next noon", new DateTime(2024, 7, 2, 12, 0, 0), hasDate: true, hasTime: true);
        AssertParsed("eod friday", new DateTime(2024, 7, 19, 17, 0, 0), hasDate: true, hasTime: true);
    }

    private static void AssertParsed(string text, DateTime expected, bool hasDate, bool hasTime)
    {
        (DateTime value, ParseDateTimeContext context) = NewCalendar().ParseDT(text, Source);

        Assert.AreEqual(expected, value, text);
        Assert.AreEqual((hasDate, hasTime), (context.HasDate, context.HasTime), text);
    }

    private static ParseDateTimeCalendar NewCalendar() => new(
        new ParseDateTimeConstants(new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero))),
        ParseDateTimeCalendar.VersionContextStyle);
}
