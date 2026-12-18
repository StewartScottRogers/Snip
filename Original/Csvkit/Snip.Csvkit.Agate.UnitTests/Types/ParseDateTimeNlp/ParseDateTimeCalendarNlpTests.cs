using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.ParseDateTimeNlp;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTimeNlp;

/// <summary>
/// Pins parsedatetime 2.6's <c>Calendar.nlp</c> (<c>__init__.py</c> lines 1939-2241) over the ported
/// <c>Calendar.parse</c>. Every expected tuple is read from the cited lines and from the partial parse
/// that takes the text. The source time is Monday 15 July 2024 10:20:30; the clock
/// (<c>time.localtime()</c>) reads 1 July 2024.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarNlpTests
{
    private const int Year = ParseDateTimeContext.AccuracyYear;
    private const int Month = ParseDateTimeContext.AccuracyMonth;
    private const int Day = ParseDateTimeContext.AccuracyDay;
    private const int Hour = ParseDateTimeContext.AccuracyHour;
    private const int Minute = ParseDateTimeContext.AccuracyMinute;
    private const int Second = ParseDateTimeContext.AccuracySecond;
    private const int Date = Year | Month | Day;

    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);

    /// <summary>
    /// Lines 2057-2066 find the whole value by <c>CRE_DATE</c> (<c>CRE_TIMEHMS</c>'s <c>20</c><c>15</c> at
    /// the same start is not further left, lines 2116-2117); lines 2228-2239 parse the one match: the
    /// date at the source's clock, from 0 to 10.
    /// </summary>
    [TestMethod]
    public void Nlp_WholeValueDate_GivesOneTupleSpanningIt()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("2015-01-01");

        AssertMatches(result, (new DateTime(2015, 1, 1, 10, 20, 30), Date, 0, 10, "2015-01-01"));
    }

    /// <summary>
    /// The date (lines 2057-2066) and then the time (<c>CRE_TIMEHMS</c>, lines 2114-2127) are two
    /// matches with only a space between them (line 2178), so lines 2211-2223 parse them together.
    /// </summary>
    [TestMethod]
    public void Nlp_WholeValueDateAndTime_GivesOneTupleSpanningBoth()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("2015-01-01 12:30");

        AssertMatches(result, (new DateTime(2015, 1, 1, 12, 30, 0), Date | Hour | Minute, 0, 16, "2015-01-01 12:30"));
    }

    /// <summary>
    /// Lines 2057-2066 find the date inside other text; the tuple spans only it, cut from the text as
    /// given (line 2233).
    /// </summary>
    [TestMethod]
    public void Nlp_DateInsideOtherText_GivesItsSpan()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("Due 2015-01-01 please");

        AssertMatches(result, (new DateTime(2015, 1, 1, 10, 20, 30), Date, 4, 14, "2015-01-01"));
    }

    /// <summary>
    /// Lines 2155-2161: <c>CRE_NLP_PREFIX</c> finds <c>on</c> before a date (<c>on 1</c> in
    /// <c>"meet on " + " 1"</c>), so the match starts at it; line 2234 parses the lowered text
    /// <c>on 2015-01-01</c>, and line 2233 keeps the given case.
    /// </summary>
    [TestMethod]
    public void Nlp_OnBeforeADate_IsTakenIntoTheMatch()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("Meet On 2015-01-01");

        AssertMatches(result, (new DateTime(2015, 1, 1, 10, 20, 30), Date, 5, 18, "On 2015-01-01"));
    }

    /// <summary>
    /// Lines 2178-2196: <c>and</c> between two dates ends the first group, which is parsed alone;
    /// lines 2211-2223 parse the second.
    /// </summary>
    [TestMethod]
    public void Nlp_TwoSeparateDates_GivesATupleForEach()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("2015-01-01 and 2016-02-03");

        AssertMatches(
            result,
            (new DateTime(2015, 1, 1, 10, 20, 30), Date, 0, 10, "2015-01-01"),
            (new DateTime(2016, 2, 3, 10, 20, 30), Date, 15, 25, "2016-02-03"));
    }

    /// <summary>Lines 2150-2152 and 2225-2226: text no search matches is None.</summary>
    [TestMethod]
    [DataRow("hello world")]
    [DataRow("")]
    public void Nlp_TextWithNone_IsNone(string text)
    {
        Assert.IsNull(Nlp(text));
    }

    /// <summary>
    /// Lines 2228-2229: one match that is only a modifier is not enough to parse; lines 2129-2137
    /// take a unit after a modifier only with nothing but white space between them, so
    /// <c>Next is the week</c> is one modifier.
    /// </summary>
    [TestMethod]
    [DataRow("next")]
    [DataRow("Next is the week")]
    public void Nlp_OnlyAModifier_IsNone(string text)
    {
        Assert.IsNull(Nlp(text));
    }

    /// <summary>
    /// Lines 2178-2196 and 2211-2213: two modifiers apart hold no date, time or units, so neither
    /// group is parsed and the result is an empty tuple, not None.
    /// </summary>
    [TestMethod]
    public void Nlp_ModifiersApart_GivesAnEmptyTuple()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("next and next");

        Assert.IsNotNull(result);
        Assert.IsEmpty(result);
    }

    /// <summary>
    /// Lines 2185 and 2193-2196: a lone modifier group is dropped and the next group, the date, is
    /// still parsed.
    /// </summary>
    [TestMethod]
    public void Nlp_ModifierApartFromADate_GivesOnlyTheDate()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("next and 2015-01-01");

        AssertMatches(result, (new DateTime(2015, 1, 1, 10, 20, 30), Date, 9, 19, "2015-01-01"));
    }

    /// <summary>
    /// Lines 2129-2146: <c>week</c> right after the modifier <c>next</c> is a units match (flags 3),
    /// next to it (line 2178), so the two are parsed together as <c>next week</c>: <c>_evalModifier</c>
    /// moves a week from <c>StartHour</c> 9 (lines 834-842).
    /// </summary>
    [TestMethod]
    public void Nlp_ModifierThenUnit_GivesOneTuple()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("next week");

        AssertMatches(result, (new DateTime(2024, 7, 22, 9, 0, 0), ParseDateTimeContext.AccuracyWeek, 0, 9, "next week"));
    }

    /// <summary>
    /// Lines 1994-2013: a units match's quantity; a <c>-</c> before it is taken in (lines 2009-2013),
    /// and <c>in</c> before it is taken in by <c>CRE_NLP_PREFIX</c>'s <c>in 3</c> (lines 2155-2161).
    /// </summary>
    [TestMethod]
    [DataRow("-3 days", 12, 0, 7)]
    [DataRow("in 3 days", 18, 0, 9)]
    [DataRow("3 days", 18, 0, 6)]
    public void Nlp_Units_GivesTheQuantityAndUnits(string text, int day, int start, int end)
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp(text);

        AssertMatches(result, (new DateTime(2024, 7, day, 10, 20, 30), Day, start, end, text));
    }

    /// <summary>
    /// Lines 2068-2127: a day word (<c>CRE_DAY</c>), a weekday (<c>CRE_WEEKDAY</c>), a time word
    /// (<c>CRE_TIME</c>), an am/pm time (<c>CRE_TIMEHMS2</c>, from <c>hours</c> to the end of
    /// <c>meridian</c>) and a time with seconds (<c>CRE_TIMEHMS</c> to the end of <c>seconds</c>).
    /// <c>noon</c> has half-day accuracy (<c>_evalTimeStr</c> line 1195).
    /// </summary>
    [TestMethod]
    [DataRow("tomorrow", 16, 9, 0, 0, Day)]
    [DataRow("friday", 19, 10, 20, 30, Day)]
    [DataRow("noon", 15, 12, 0, 0, ParseDateTimeContext.AccuracyHalfDay)]
    [DataRow("3pm", 15, 15, 0, 0, Hour)]
    [DataRow("12:30:45", 15, 12, 30, 45, Hour | Minute | Second)]
    public void Nlp_DayWeekdayAndTimeWords_GiveOneTuple(string text, int day, int hour, int minute, int second, int accuracy)
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp(text);

        AssertMatches(result, (new DateTime(2024, 7, day, hour, minute, second), accuracy, 0, text.Length, text));
    }

    /// <summary>
    /// Lines 1968-1970: a word's full stop before a space and the quotes about a word become spaces,
    /// keeping every position, and the text is lowered; line 2233 cuts the matched text from the text
    /// as given, while line 2234 parses the changed text.
    /// </summary>
    [TestMethod]
    [DataRow("Jan. 1 2015", 2015, 1, 1, 10, 20, 30, Date, 0, 11, "Jan. 1 2015")]
    [DataRow("'tomorrow'", 2024, 7, 16, 9, 0, 0, Day, 1, 9, "tomorrow")]
    public void Nlp_FullStopsAndQuotes_KeepPositions(
        string text, int year, int month, int day, int hour, int minute, int second, int accuracy, int start, int end, string matched)
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp(text);

        AssertMatches(result, (new DateTime(year, month, day, hour, minute, second), accuracy, start, end, matched));
    }

    /// <summary>Lines 2232-2237: positions count code points, as CPython's <c>str</c> does, not UTF-16 units.</summary>
    [TestMethod]
    public void Nlp_TextBeyondTheBasicPlane_CountsCodePoints()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = Nlp("\U0001F600 2015-01-01");

        AssertMatches(result, (new DateTime(2015, 1, 1, 10, 20, 30), Date, 2, 12, "2015-01-01"));
    }

    /// <summary>
    /// <c>nlp</c> with a <c>datetime</c> source, as agate passes <c>ZERO_DT</c>: <c>parse</c> reads its
    /// <c>timetuple()</c> (line 1821).
    /// </summary>
    [TestMethod]
    public void Nlp_DateTimeSource_ParsesFromIt()
    {
        IReadOnlyList<ParseDateTimeNlpMatch>? result = NewCalendar().Nlp("3pm", new DateTime(1, 1, 1));

        AssertMatches(result, (new DateTime(1, 1, 1, 15, 0, 0), Hour, 0, 3, "3pm"));
    }

    /// <summary><c>nlp</c>'s default <c>sourceTime=None</c>: <c>parse</c> starts from <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void Nlp_NoSource_StartsFromTheLocalTime()
    {
        PythonStructTime now = PythonStructTime.LocalTime(Clock);

        IReadOnlyList<ParseDateTimeNlpMatch>? result = NewCalendar().Nlp("3pm");

        AssertMatches(result, (new DateTime(now.Year, now.Month, now.Day, 15, 0, 0), Hour, 0, 3, "3pm"));
    }

    /// <summary>
    /// Lines 1999-2001: a units match <c>_UnitsTrapped</c> takes for a day suffix (<c>1st</c>, with a
    /// <c>CRE_UNITS</c> that matches it) is not taken, and nothing else matches.
    /// </summary>
    [TestMethod]
    public void Nlp_TrappedDaySuffix_IsNotAUnitsMatch()
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        calendar.Ptc.CreSource["CRE_UNITS"] = @"(?P<qty>\d+(?P<units>st))";

        Assert.IsNull(calendar.Nlp("1st", Source));
    }

    /// <summary>
    /// Lines 2081-2082: a weekday match is not taken when the whole rest of the text is a
    /// <c>dayOffsets</c> key (here with a <c>CRE_WEEKDAY</c> that matches <c>today</c> and no <c>CRE_DAY</c>).
    /// </summary>
    [TestMethod]
    public void Nlp_WeekdayMatchOnADayOffset_IsNotTaken()
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        calendar.Ptc.CreSource["CRE_WEEKDAY"] = "today";
        calendar.Ptc.CreSource["CRE_DAY"] = "(?!)";

        Assert.IsNull(calendar.Nlp("today", Source));
    }

    /// <summary><c>nlp</c> takes a calendar and text; <see langword="null"/> is refused.</summary>
    [TestMethod]
    public void Nlp_NullArguments_ThrowArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ParseDateTimeCalendarNlp.Nlp(null!, "3pm", Source));
        Assert.ThrowsExactly<ArgumentNullException>(() => ParseDateTimeCalendarNlp.Nlp(null!, "3pm", DateTime.MinValue));
        Assert.ThrowsExactly<ArgumentNullException>(() => NewCalendar().Nlp(null!, Source));
    }

    private static IReadOnlyList<ParseDateTimeNlpMatch>? Nlp(string text) => NewCalendar().Nlp(text, Source);

    private static void AssertMatches(
        IReadOnlyList<ParseDateTimeNlpMatch>? result,
        params (DateTime Value, int Accuracy, int Start, int End, string MatchedText)[] expected)
    {
        Assert.IsNotNull(result);
        Assert.HasCount(expected.Length, result);
        for (int i = 0; i < expected.Length; i++)
        {
            ParseDateTimeNlpMatch actual = result[i];
            Assert.AreEqual(
                expected[i],
                (actual.Value, actual.Context.Accuracy, actual.Start, actual.End, actual.MatchedText),
                $"tuple {i}");
        }
    }

    private static ParseDateTimeCalendar NewCalendar() =>
        new(new ParseDateTimeConstants(Clock), ParseDateTimeCalendar.VersionContextStyle);
}
