using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's <c>_evalModifier</c> (lines 761-1015) and <c>_partialParseModifier</c>
/// (1283-1317). Every expected value is read from the cited lines. The source time is Monday
/// 15 July 2024 10:20:30. Where <c>_evalModifier</c> calls <c>self.parse</c> (ported by BL-231), a fake
/// nested parse records the text and source it was given and answers a fixed time and accuracy.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarModifiersTests
{
    private const int Year = ParseDateTimeContext.AccuracyYear;
    private const int Month = ParseDateTimeContext.AccuracyMonth;
    private const int Week = ParseDateTimeContext.AccuracyWeek;
    private const int Day = ParseDateTimeContext.AccuracyDay;
    private const int HalfDay = ParseDateTimeContext.AccuracyHalfDay;
    private const int Hour = ParseDateTimeContext.AccuracyHour;

    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);

    /// <summary>
    /// <c>_partialParseModifier</c> lines 1301-1317 over <c>_evalModifier</c>: <c>next month</c> is the
    /// first of next month at <c>StartHour</c> (lines 826-831), <c>last friday</c> the Friday before
    /// (lines 914-927, <c>DOWParseStyle</c> 1), <c>end of month</c> its last day (lines 813-816). Each
    /// leaves <c>'%s %s' % ('', '')</c> (line 1015).
    /// </summary>
    [TestMethod]
    [DataRow("next month", 2024, 8, 1, 9, 0, 0, 3, 214, -1, Month)]
    [DataRow("last friday", 2024, 7, 12, 9, 0, 0, 4, 194, -1, Day)]
    [DataRow("end of month", 2024, 7, 31, 9, 0, 0, 0, 197, 0, Month)]
    public void PartialParseModifier_ModifierAndUnit_AppliesTheModifier(
        string text, int year, int month, int day, int hour, int minute, int second, int weekDay, int yearDay, int isDst, int accuracy)
    {
        ((string, PythonStructTime?, bool) result, int contextAccuracy) = Evaluate(calendar => calendar.PartialParseModifier(text, Source));

        Assert.AreEqual((" ", (PythonStructTime?)new PythonStructTime(year, month, day, hour, minute, second, weekDay, yearDay, isDst), true), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary>
    /// <c>_partialParseModifier</c> lines 1305-1306 and <c>_evalModifier</c> lines 952-1010: a modifier
    /// with nothing after it changes nothing and leaves <c>' '</c>; a missing source stays None (line
    /// 778 reads <c>time.localtime()</c> only into the locals).
    /// </summary>
    [TestMethod]
    public void PartialParseModifier_ModifierAlone_LeavesTheSource()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar => calendar.PartialParseModifier("next", Source));
        ((string, PythonStructTime?, bool) withoutSource, _) = Evaluate(calendar => calendar.PartialParseModifier("next", null));

        Assert.AreEqual((" ", (PythonStructTime?)Source, true), result);
        Assert.AreEqual(0, accuracy);
        Assert.AreEqual((" ", (PythonStructTime?)null, true), withoutSource);
    }

    /// <summary><c>_evalModifier</c> lines 1005-1008: <c>eod</c> alone is 17:00 by <c>getSource</c>, with half-day accuracy.</summary>
    [TestMethod]
    public void PartialParseModifier_ReSourceModifierAlone_SetsItsTimeOfDay()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar => calendar.PartialParseModifier("eod", Source));

        Assert.AreEqual((" ", (PythonStructTime?)(Source with { Hour = 17, Minute = 0, Second = 0 }), true), result);
        Assert.AreEqual(HalfDay, accuracy);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 985-1003: <c>3 days ago</c> takes <c>3 days</c> as chunk1, multiplies its
    /// last number by <c>ago</c>'s -1 and parses <c>-3.0 days</c> (what
    /// <c>ParseDateTimeCalendarUnitsTests</c> pins as three days back), taking its time.
    /// </summary>
    [TestMethod]
    public void PartialParseModifier_QuantityBeforeModifier_ParsesItTimesTheOffset()
    {
        PythonStructTime parsed = new(2024, 7, 12, 10, 20, 30, 4, 194, -1);
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(
            calendar => calendar.PartialParseModifier("3 days ago", Source), FakeParse(calls, parsed, Day));

        Assert.AreEqual((" ", (PythonStructTime?)parsed, true), result);
        Assert.AreEqual(0, accuracy);
        CollectionAssert.AreEqual(new List<(string, PythonStructTime?)> { ("-3.0 days", Source) }, calls);
    }

    /// <summary><c>_partialParseModifier</c> line 1317: text without a modifier is returned as it was.</summary>
    [TestMethod]
    public void PartialParseModifier_NoModifier_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) result, _) = Evaluate(calendar => calendar.PartialParseModifier("soon", Source));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), result);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 811-883: <c>end of</c> (offset 0), a modifier of offset 2 (none in
    /// en_US, so the test adds <c>twice</c>) and <c>next</c> on week, day, hour, year and month units.
    /// </summary>
    [TestMethod]
    [DataRow("twice", "month", 2024, 8, 15, 9, 0, 0, 3, 228, -1, Month)]
    [DataRow("end of", "week", 2024, 7, 19, 17, 0, 0, 4, 201, -1, Week)]
    [DataRow("next", "week", 2024, 7, 22, 9, 0, 0, 0, 204, -1, Week)]
    [DataRow("twice", "wk", 2024, 7, 22, 9, 0, 0, 0, 204, -1, Week)]
    [DataRow("end of", "day", 2024, 7, 15, 17, 0, 0, 0, 197, 0, HalfDay | Day)]
    [DataRow("twice", "day", 2024, 7, 16, 10, 20, 30, 1, 198, -1, Day)]
    [DataRow("next", "day", 2024, 7, 16, 9, 0, 0, 1, 198, -1, Day)]
    [DataRow("end of", "hour", 2024, 7, 15, 10, 0, 0, 0, 197, 0, Hour)]
    [DataRow("next", "hour", 2024, 7, 15, 11, 0, 0, 0, 197, -1, Hour)]
    [DataRow("end of", "year", 2024, 12, 31, 10, 20, 30, 0, 197, 0, Year)]
    [DataRow("twice", "year", 2025, 7, 15, 10, 20, 30, 0, 197, 0, Year)]
    [DataRow("next", "year", 2025, 1, 1, 9, 0, 0, 0, 197, 0, Year)]
    public void EvalModifier_Unit_MovesBySourceLines(
        string modifier, string unit, int year, int month, int day, int hour, int minute, int second, int weekDay, int yearDay, int isDst, int accuracy)
    {
        ((string, PythonStructTime?) result, int contextAccuracy) = Evaluate(calendar =>
        {
            calendar.Ptc.Locale.Modifiers["twice"] = 2;
            return calendar.EvalModifier(modifier, string.Empty, unit, Source);
        });

        Assert.AreEqual((" ", (PythonStructTime?)new PythonStructTime(year, month, day, hour, minute, second, weekDay, yearDay, isDst)), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>_evalModifier</c> lines 817-820: offset 2 on a month's last day goes to next month's last day.</summary>
    [TestMethod]
    public void EvalModifier_OffsetTwoOnLastDayOfMonth_GoesToNextMonthsLastDay()
    {
        ((string, PythonStructTime?) result, _) = Evaluate(calendar =>
        {
            calendar.Ptc.Locale.Modifiers["twice"] = 2;
            return calendar.EvalModifier("twice", string.Empty, "month", new PythonStructTime(2024, 7, 31, 10, 20, 30, 2, 213, 0));
        });

        Assert.AreEqual((" ", (PythonStructTime?)new PythonStructTime(2024, 8, 31, 9, 0, 0, 5, 244, -1)), result);
    }

    /// <summary><c>_evalModifier</c> lines 885-896: <c>eom</c> is this month's last day, <c>eoy</c> 31 December, at <c>StartHour</c>.</summary>
    [TestMethod]
    [DataRow("eom", 7, 31, Day)]
    [DataRow("eoy", 12, 31, Month)]
    public void EvalModifier_EndOfMonthOrYear_SetsItsLastDay(string modifier, int month, int day, int accuracy)
    {
        ((string, PythonStructTime?) result, int contextAccuracy) = Evaluate(calendar => calendar.EvalModifier(modifier, string.Empty, string.Empty, Source));

        Assert.AreEqual((" ", (PythonStructTime?)(Source with { Month = month, Day = day, Hour = 9, Minute = 0, Second = 0 })), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary>
    /// <c>_evalModifier</c>: line 772 raises <c>KeyError</c> for an unknown modifier, line 920 for a
    /// weekday spelling <c>WeekdayOffsets</c> lacks, and a None <c>daysInMonth</c> (a month outside 1
    /// to 12, or December's next) is the <c>TypeError</c> the tuple's day cannot hold.
    /// </summary>
    [TestMethod]
    [DataRow("soon", "month", 7, 15, "KeyError", "'soon'")]
    [DataRow("next", "Friday", 7, 15, "KeyError", "'Friday'")]
    [DataRow("end of", "month", 13, 15, "TypeError", "'NoneType' object cannot be interpreted as an integer")]
    [DataRow("eom", "", 13, 15, "TypeError", "'NoneType' object cannot be interpreted as an integer")]
    [DataRow("twice", "month", 12, 31, "TypeError", "'NoneType' object cannot be interpreted as an integer")]
    public void EvalModifier_BadModifierOrSource_Raises(string modifier, string unit, int month, int day, string typeName, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar =>
        {
            calendar.Ptc.Locale.Modifiers["twice"] = 2;
            return calendar.EvalModifier(modifier, string.Empty, unit, Source with { Month = month, Day = day });
        }));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary><c>_evalModifier</c> lines 903-911: <c>eod friday</c> parses the weekday and sets 17:00.</summary>
    [TestMethod]
    public void EvalModifier_EndOfDayWeekday_ParsesItAtFivePm()
    {
        PythonStructTime friday = new(2024, 7, 19, 10, 20, 30, 4, 201, -1);
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?) result, int accuracy) = Evaluate(
            calendar => calendar.EvalModifier("eod", string.Empty, "friday", Source), FakeParse(calls, friday, Day));

        Assert.AreEqual((" ", (PythonStructTime?)(friday with { Hour = 17, Minute = 0, Second = 0 })), result);
        Assert.AreEqual(Hour | HalfDay | Day, accuracy);
        CollectionAssert.AreEqual(new List<(string, PythonStructTime?)> { ("friday", Source) }, calls);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 914-937: <c>one day before thursday</c> goes to this week's Thursday
    /// and back by the parsed day's <c>time.mktime</c> difference; a parse that finds nothing keeps
    /// chunk1, and <c>next</c> (not relative) moves a week on without parsing it.
    /// </summary>
    [TestMethod]
    [DataRow("before", Day, " ", 2024, 7, 17, 2, 199)]
    [DataRow("before", 0, "one day ", 2024, 7, 18, 3, 200)]
    [DataRow("next", Day, "one day ", 2024, 7, 25, 3, 207)]
    public void EvalModifier_ChunkBeforeWeekday_AppliesItInTheModifiersDirection(
        string modifier, int parsedAccuracy, string remaining, int year, int month, int day, int weekDay, int yearDay)
    {
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?) result, int accuracy) = Evaluate(
            calendar => calendar.EvalModifier(modifier, "one day", "thursday", Source),
            FakeParse(calls, Source with { Day = 16, WeekDay = 1, YearDay = 198 }, parsedAccuracy));

        Assert.AreEqual((remaining, (PythonStructTime?)new PythonStructTime(year, month, day, 9, 0, 0, weekDay, yearDay, -1)), result);
        Assert.AreEqual(Day, accuracy);
    }

    /// <summary><c>_evalModifier</c> line 933: with no source, <c>time.mktime(None)</c> raises <c>TypeError</c>.</summary>
    [TestMethod]
    public void EvalModifier_ChunkBeforeWeekdayWithoutSource_RaisesTypeError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(
            calendar => calendar.EvalModifier("before", "one day", "thursday", null), FakeParse([], Source, Day)));

        Assert.AreEqual("TypeError", error.TypeName);
        Assert.AreEqual("Tuple or struct_time argument required", error.Message);
    }

    /// <summary><c>_evalModifier</c> lines 942-950: <c>next noon</c> parses the word with no source and moves it <c>offset</c> days.</summary>
    [TestMethod]
    public void EvalModifier_TimeWord_ParsesItAndMovesByDays()
    {
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?) result, int accuracy) = Evaluate(
            calendar => calendar.EvalModifier("next", string.Empty, "noon", Source),
            FakeParse(calls, Source with { Hour = 12, Minute = 0, Second = 0 }, HalfDay));

        Assert.AreEqual((" ", (PythonStructTime?)new PythonStructTime(2024, 7, 16, 12, 0, 0, 1, 198, -1)), result);
        Assert.AreEqual(0, accuracy);
        CollectionAssert.AreEqual(new List<(string, PythonStructTime?)> { ("noon", null) }, calls);
    }

    /// <summary>
    /// <c>_evalModifier</c> lines 960-983: the unit and the rest are parsed as the source time; a month
    /// name moves <c>offset</c> years; a parse that finds nothing keeps the source and chunk2.
    /// </summary>
    [TestMethod]
    [DataRow("january", "", Month, " ", 2026, 1, 1, 3, 1)]
    [DataRow("Jan", "", Day, " ", 2026, 1, 1, 3, 1)]
    [DataRow("tomorrow", "", Day, " ", 2025, 1, 1, 2, 1)]
    [DataRow("noon", "today", HalfDay, " ", 2025, 1, 1, 2, 1)]
    [DataRow("soon", "later", 0, " later", 2024, 7, 15, 0, 197)]
    public void EvalModifier_OtherText_ParsesItAsTheSource(
        string unit, string rest, int parsedAccuracy, string remaining, int year, int month, int day, int weekDay, int yearDay)
    {
        PythonStructTime parsed = new(2025, 1, 1, 9, 0, 0, 2, 1, -1);
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?) result, _) = Evaluate(
            calendar => calendar.EvalModifier("next", string.Empty, (unit + " " + rest).Trim(), Source),
            FakeParse(calls, parsed, parsedAccuracy));

        PythonStructTime expected = parsedAccuracy == 0 ? Source : parsed with { Year = year, Month = month, Day = day, WeekDay = weekDay, YearDay = yearDay };
        Assert.AreEqual((remaining, (PythonStructTime?)expected), result);
        CollectionAssert.AreEqual(new List<(string, PythonStructTime?)> { (unit + " " + rest, Source) }, calls);
    }

    /// <summary><c>_evalModifier</c> lines 985-1003: chunk1 with no number is parsed as it is and dropped.</summary>
    [TestMethod]
    public void EvalModifier_ChunkWithoutNumber_ParsesItAsItIs()
    {
        List<(string, PythonStructTime?)> calls = [];

        ((string, PythonStructTime?) result, _) = Evaluate(
            calendar => calendar.EvalModifier("before", " soon ", string.Empty, Source), FakeParse(calls, Source with { Year = 1999 }, 0));

        Assert.AreEqual((" ", (PythonStructTime?)Source), result);
        CollectionAssert.AreEqual(new List<(string, PythonStructTime?)> { ("soon", Source) }, calls);
    }

    /// <summary>
    /// With no test's own nested parse, <c>self.parse</c> is the ported <c>Calendar.parse</c> (ADR-0118):
    /// <c>3 days ago</c> parses <c>-3.0 days</c> back from the source (lines 985-1003); <c>next noon</c>
    /// parses <c>noon</c> from <c>time.localtime()</c>, 1 July, and adds a day (lines 941-948);
    /// <c>eod friday</c> parses <c>friday</c>, the Friday after the source, and sets 17:00 (lines 903-907).
    /// The nested parse's accuracy reaches the open context as its <c>with</c> block exits.
    /// </summary>
    [TestMethod]
    [DataRow("3 days ago", 2024, 7, 12, 10, 20, 30, 4, 194, Day)]
    [DataRow("next noon", 2024, 7, 2, 12, 0, 0, 1, 184, HalfDay)]
    [DataRow("eod friday", 2024, 7, 19, 17, 0, 0, 4, 201, Day | HalfDay | Hour)]
    public void PartialParseModifier_RealNestedParse_ParsesThroughCalendarParse(
        string text, int year, int month, int day, int hour, int minute, int second, int weekDay, int yearDay, int accuracy)
    {
        ((string Remaining, PythonStructTime? SourceTime, bool Matched) result, int contextAccuracy) =
            Evaluate(calendar => calendar.PartialParseModifier(text, Source));

        Assert.AreEqual(new PythonStructTime(year, month, day, hour, minute, second, weekDay, yearDay, -1), result.SourceTime);
        Assert.IsTrue(result.Matched);
        Assert.AreEqual(string.Empty, result.Remaining.Trim());
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    private static Func<string, PythonStructTime?, (PythonStructTime, ParseDateTimeContext)> FakeParse(
        List<(string, PythonStructTime?)> calls, PythonStructTime value, int accuracy) =>
        (text, sourceTime) =>
        {
            calls.Add((text, sourceTime));
            return (value, new ParseDateTimeContext(accuracy));
        };

    private static (T Result, int Accuracy) Evaluate<T>(
        Func<ParseDateTimeCalendar, T> parse, Func<string, PythonStructTime?, (PythonStructTime, ParseDateTimeContext)>? nestedParse = null)
    {
        ParseDateTimeCalendar calendar = new(
            new ParseDateTimeConstants(new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero))),
            ParseDateTimeCalendar.VersionContextStyle);
        if (nestedParse is not null)
        {
            calendar.NestedParse = nestedParse;
        }

        return calendar.RunInContext(context => (parse(calendar), context.Accuracy));
    }
}
