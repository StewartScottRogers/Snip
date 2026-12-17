using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Calendar;

/// <summary>
/// Pins parsedatetime 2.6's date parsing (<c>__init__.py</c>): <c>parseDate</c>, <c>parseDateText</c>,
/// <c>_CalculateDOWDelta</c>, the date, day and weekday evaluations and partial parses, and <c>inc</c>.
/// Every expected value is read from the cited lines. The source time is Monday 15 July 2024 10:20:30;
/// the clock's <c>time.localtime()</c> is Monday 1 July 2024 12:00:00 in daylight saving time.
/// </summary>
[TestClass]
public sealed class ParseDateTimeCalendarDatesTests
{
    private const int Year = ParseDateTimeContext.AccuracyYear;
    private const int Month = ParseDateTimeContext.AccuracyMonth;
    private const int Day = ParseDateTimeContext.AccuracyDay;

    private static readonly PythonStructTime Source = new(2024, 7, 15, 10, 20, 30, 0, 197, 0);
    private static readonly PythonStructTime LocalNow = new(2024, 7, 1, 12, 0, 0, 0, 183, 1);

    /// <summary>
    /// <c>parseDate</c> lines 420-480: the numbers split at <c>CRE_DATE2</c>'s <c>/</c>, <c>.</c> or
    /// <c>-</c> (line 2606) and placed by <c>dp_order</c> (year first past 31), a
    /// past date without a year moved on by <c>YearParseStyle</c> (line 445), the birthday epoch
    /// (lines 454-457), and the source's other fields kept.
    /// </summary>
    [TestMethod]
    [DataRow("2015-01-01", 2015, 1, 1, Month | Day | Year)]
    [DataRow("1/1/2015", 2015, 1, 1, Month | Day | Year)]
    [DataRow("01/01/15", 2015, 1, 1, Month | Day | Year)]
    [DataRow("2015/1/2", 2015, 1, 2, Month | Day | Year)]
    [DataRow(" 1 / 2 / 99", 1999, 1, 2, Month | Day | Year)]
    [DataRow("1.1", 2025, 1, 1, Month | Day)]
    [DataRow("1/1", 2025, 1, 1, Month | Day)]
    [DataRow("7/14", 2025, 7, 14, Month | Day)]
    [DataRow("7/15", 2024, 7, 15, Month | Day)]
    [DataRow("12/31", 2024, 12, 31, Month | Day)]
    [DataRow("2/29/2024", 2024, 2, 29, Month | Day | Year)]
    public void ParseDate_ValidDate_ReturnsItOverTheSourceWithItsAccuracy(string text, int year, int month, int day, int accuracy)
    {
        (PythonStructTime time, int contextAccuracy) = Evaluate(calendar => calendar.ParseDate(text, Source));

        Assert.AreEqual(Source with { Year = year, Month = month, Day = day }, time);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>parseDate</c> lines 467-475: a day past the month, a month outside 1 to 12 or a day 0 gives <c>time.localtime()</c> and no accuracy.</summary>
    [TestMethod]
    [DataRow("2/30/2015")]
    [DataRow("2/29/2023")]
    [DataRow("13/1/2015")]
    [DataRow("0/1/2015")]
    [DataRow("1/0/2015")]
    [DataRow("99999999999/13/1")]
    public void ParseDate_InvalidDate_ReturnsLocalTime(string text)
    {
        (PythonStructTime time, int contextAccuracy) = Evaluate(calendar => calendar.ParseDate(text, Source));

        Assert.AreEqual(LocalNow, time);
        Assert.AreEqual(0, contextAccuracy);
    }

    /// <summary><c>parseDate</c> lines 407-408: no source time starts from <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void ParseDate_NoSourceTime_StartsFromLocalTime()
    {
        (PythonStructTime time, _) = Evaluate(calendar => calendar.ParseDate("1/1/2015"));

        Assert.AreEqual(LocalNow with { Year = 2015, Month = 1, Day = 1 }, time);
    }

    /// <summary><c>parseDate</c> lines 425 and 434: a part that is not an integer raises <c>int()</c>'s <c>ValueError</c>.</summary>
    [TestMethod]
    [DataRow("jan", "invalid literal for int() with base 10: 'jan'")]
    [DataRow("1/x/2015", "invalid literal for int() with base 10: 'x'")]
    public void ParseDate_NotAnInteger_RaisesValueError(string text, string message)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar => calendar.ParseDate(text, Source)));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    /// <summary><c>parseDate</c> line 470: a valid date whose year is past a C int raises <c>OverflowError</c> in the struct time.</summary>
    [TestMethod]
    public void ParseDate_YearPastACInt_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar => calendar.ParseDate("99999999999/1/1", Source)));

        Assert.AreEqual("OverflowError", error.TypeName);
    }

    /// <summary>
    /// <c>parseDateText</c> lines 510-542: <c>CRE_DATE3</c> on the lowered text, a missing day 1, a
    /// two-digit year by the birthday epoch, a missing year moved on when the day has passed.
    /// </summary>
    [TestMethod]
    [DataRow("Jan 1 2015", 2015, 1, 1, Month | Day | Year)]
    [DataRow("1 January 2015", 2015, 1, 1, Month | Day | Year)]
    [DataRow("January 2015", 2015, 1, 1, Month | Year)]
    [DataRow("dec 5 15", 2024, 12, 15, Month | Day)]
    [DataRow("dec 5 99", 1999, 12, 5, Month | Day | Year)]
    [DataRow("Jan 1", 2025, 1, 1, Month | Day)]
    [DataRow("jul 14", 2025, 7, 14, Month | Day)]
    [DataRow("jul 15", 2024, 7, 15, Month | Day)]
    [DataRow("jul 20", 2024, 7, 20, Month | Day)]
    [DataRow("aug", 2024, 8, 1, Month)]
    public void ParseDateText_ValidDate_ReturnsItOverTheSourceWithItsAccuracy(string text, int year, int month, int day, int accuracy)
    {
        (PythonStructTime time, int contextAccuracy) = Evaluate(calendar => calendar.ParseDateText(text, Source));

        Assert.AreEqual(Source with { Year = year, Month = month, Day = day }, time);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>parseDateText</c> lines 538-544: a day 0 or past the month gives <c>time.localtime()</c>.</summary>
    [TestMethod]
    [DataRow("feb 30 2015")]
    [DataRow("jan 00 2015")]
    public void ParseDateText_InvalidDay_ReturnsLocalTime(string text)
    {
        (PythonStructTime time, int contextAccuracy) = Evaluate(calendar => calendar.ParseDateText(text, Source));

        Assert.AreEqual(LocalNow, time);
        Assert.AreEqual(0, contextAccuracy);
    }

    /// <summary><c>parseDateText</c> lines 504-505: no source time starts from <c>time.localtime()</c>.</summary>
    [TestMethod]
    public void ParseDateText_NoSourceTime_StartsFromLocalTime()
    {
        (PythonStructTime time, _) = Evaluate(calendar => calendar.ParseDateText("Jan 1 2015"));

        Assert.AreEqual(LocalNow with { Year = 2015, Month = 1, Day = 1 }, time);
    }

    /// <summary><c>parseDateText</c> lines 511-512: text without a month name leaves <c>m</c> None, and <c>m.group</c> raises.</summary>
    [TestMethod]
    public void ParseDateText_NoMonthName_RaisesAttributeError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar => calendar.ParseDateText("2015-01-01", Source)));

        Assert.AreEqual("AttributeError", error.TypeName);
        Assert.AreEqual("'NoneType' object has no attribute 'group'", error.Message);
    }

    /// <summary><c>_CalculateDOWDelta</c> lines 704-731, for each style, with and without a modifier.</summary>
    [TestMethod]
    [DataRow(0, 2, 2, 1, false, 2)]
    [DataRow(3, 1, 2, 1, false, 5)]
    [DataRow(3, 3, 2, 1, false, 7)]
    [DataRow(3, 3, 2, 1, true, 0)]
    [DataRow(3, 1, 2, -1, false, -2)]
    [DataRow(1, 3, 2, -1, false, -5)]
    [DataRow(1, 3, 2, 0, false, 2)]
    [DataRow(3, 1, 2, 0, false, -2)]
    [DataRow(0, 6, -1, 1, false, -1)]
    [DataRow(6, 0, -1, 1, false, -6)]
    [DataRow(0, 6, 1, -1, false, 6)]
    [DataRow(0, 1, 0, -1, false, 1)]
    public void CalculateDowDelta_ReturnsTheDayDelta(int wd, int wkdy, int offset, int style, bool currentDayStyle, int expected) =>
        Assert.AreEqual(expected, ParseDateTimeCalendar.CalculateDowDelta(wd, wkdy, offset, style, currentDayStyle));

    /// <summary>
    /// <c>_partialParseDayStr</c> lines 1541-1557 and <c>_evalDayStr</c> lines 1130-1154: the day word's
    /// offset from the source date at <c>StartHour</c> 9:00, a word not in <c>dayOffsets</c> (its case)
    /// offset 0, the text around it joined by a space.
    /// </summary>
    [TestMethod]
    [DataRow("today", "", 2024, 7, 15, 0, 197)]
    [DataRow("tomorrow at noon", "  at noon", 2024, 7, 16, 1, 198)]
    [DataRow("since yesterday", "since  ", 2024, 7, 14, 6, 196)]
    [DataRow("Tomorrow", "", 2024, 7, 15, 0, 197)]
    public void PartialParseDayStr_DayWord_ReturnsTheDayAtTheStartHour(string text, string remaining, int year, int month, int day, int weekDay, int yearDay)
    {
        ((string Text, PythonStructTime? SourceTime, bool Matched) result, int accuracy) =
            Evaluate(calendar => calendar.PartialParseDayStr(text, Source));

        Assert.AreEqual((remaining, new PythonStructTime(year, month, day, 9, 0, 0, weekDay, yearDay, -1), true), result);
        Assert.AreEqual(Day, accuracy);
    }

    /// <summary><c>_partialParseDayStr</c> lines 1542-1559: text without a day word is returned as it is.</summary>
    [TestMethod]
    public void PartialParseDayStr_NoDayWord_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar => calendar.PartialParseDayStr("soon", Source));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), result);
        Assert.AreEqual(0, accuracy);
    }

    /// <summary><c>_evalDayStr</c> line 1152: a source date <c>datetime</c> refuses raises its <c>ValueError</c>.</summary>
    [TestMethod]
    public void PartialParseDayStr_InvalidSourceDate_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => Evaluate(calendar => calendar.PartialParseDayStr("today", Source with { Month = 13 })));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("month must be in 1..12, not 13", error.Message);
    }

    /// <summary><c>_evalDayStr</c> line 1154: a day past 9999-12-31 raises <c>OverflowError</c>.</summary>
    [TestMethod]
    public void PartialParseDayStr_PastTheCalendar_RaisesOverflowError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(
            () => Evaluate(calendar => calendar.PartialParseDayStr("tomorrow", new PythonStructTime(9999, 12, 31, 0, 0, 0, 4, 365, 0))));

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("date value out of range", error.Message);
    }

    /// <summary>
    /// <c>_partialParseWeekday</c> lines 1580-1602 and <c>_evalWeekday</c> lines 1156-1179: the weekday
    /// moved from the source Monday by <c>_CalculateDOWDelta</c> with <c>DOWParseStyle</c> 1 and
    /// <c>CurrentDOWParseStyle</c> false, so Monday itself is next week's.
    /// </summary>
    [TestMethod]
    [DataRow("friday", "", 2024, 7, 19, 4, 201)]
    [DataRow("next monday", "next  ", 2024, 7, 22, 0, 204)]
    [DataRow("tue at noon", "  at noon", 2024, 7, 16, 1, 198)]
    public void PartialParseWeekday_Weekday_ReturnsItsDayAtTheSourceTime(string text, string remaining, int year, int month, int day, int weekDay, int yearDay)
    {
        ((string Text, PythonStructTime? SourceTime, bool Matched) result, int accuracy) =
            Evaluate(calendar => calendar.PartialParseWeekday(text, Source));

        Assert.AreEqual((remaining, new PythonStructTime(year, month, day, 10, 20, 30, weekDay, yearDay, -1), true), result);
        Assert.AreEqual(Day, accuracy);
    }

    /// <summary><c>_partialParseWeekday</c> line 1597: a context that already has a date leaves the source time, though the weekday is cut out.</summary>
    [TestMethod]
    public void PartialParseWeekday_ContextHasDate_KeepsTheSourceTime()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar =>
        {
            calendar.CurrentContext.UpdateAccuracy(Month);
            return calendar.PartialParseWeekday("on friday", Source);
        });

        Assert.AreEqual(("on  ", (PythonStructTime?)Source, true), result);
        Assert.AreEqual(Month, accuracy);
    }

    /// <summary><c>_partialParseWeekday</c> lines 1583-1604: text without a weekday is returned as it is.</summary>
    [TestMethod]
    public void PartialParseWeekday_NoWeekday_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) result, _) = Evaluate(calendar => calendar.PartialParseWeekday("soon", Source));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), result);
    }

    /// <summary><c>_evalWeekday</c> line 1167: <c>WeekdayOffsets</c> holds only lower case, so a capitalised name raises <c>KeyError</c>.</summary>
    [TestMethod]
    public void PartialParseWeekday_CapitalisedName_RaisesKeyError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Evaluate(calendar => calendar.PartialParseWeekday("Friday", Source)));

        Assert.AreEqual("KeyError", error.TypeName);
        Assert.AreEqual("'Friday'", error.Message);
    }

    /// <summary><c>_partialParseWeekday</c> line 1578: <c>currentContext</c> outside a context raises <c>RuntimeError</c>.</summary>
    [TestMethod]
    public void PartialParseWeekday_OutsideAContext_RaisesRuntimeError()
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        PythonException error = Assert.ThrowsExactly<PythonException>(() => calendar.PartialParseWeekday("friday", Source));

        Assert.AreEqual("RuntimeError", error.TypeName);
    }

    /// <summary><c>_partialParseDateStd</c> lines 1500-1515 and <c>_evalDateStd</c> lines 1114-1122: the first <c>CRE_DATE</c> date read by <c>parseDate</c>.</summary>
    [TestMethod]
    [DataRow("1/2/2015", "", 2015, 1, 2, Month | Day | Year)]
    [DataRow("on 1/2/2015 at noon", "on   at noon", 2015, 1, 2, Month | Day | Year)]
    [DataRow("12.25 ok", "  ok", 2024, 12, 25, Month | Day)]
    public void PartialParseDateStd_Date_ReturnsItAndTheTextLeft(string text, string remaining, int year, int month, int day, int accuracy)
    {
        ((string Text, PythonStructTime? SourceTime, bool Matched) result, int contextAccuracy) =
            Evaluate(calendar => calendar.PartialParseDateStd(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)(Source with { Year = year, Month = month, Day = day }), true), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary><c>_partialParseDateStd</c> lines 1500-1517: text without a date is returned as it is.</summary>
    [TestMethod]
    public void PartialParseDateStd_NoDate_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) result, _) = Evaluate(calendar => calendar.PartialParseDateStd("soon", Source));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), result);
    }

    /// <summary>
    /// <c>_partialParseDateStr</c> lines 1429-1481 and <c>_evalDateStr</c> lines 1103-1112: the first
    /// <c>CRE_DATE3</c> date read by <c>parseDateText</c>, a following time left in the text.
    /// </summary>
    [TestMethod]
    [DataRow("jan 1 2015", "", 2015, 1, 1, Month | Day | Year)]
    [DataRow("on jan 1 2015", "on ", 2015, 1, 1, Month | Day | Year)]
    [DataRow("jan 1 2015 10:30", "  10:30", 2015, 1, 1, Month | Day | Year)]
    [DataRow("jan 1 10:30", "  10:30", 2025, 1, 1, Month | Day)]
    [DataRow("jan 1 5pm", "  5pm", 2025, 1, 1, Month | Day)]
    [DataRow("jan 1 foo", "  foo", 2025, 1, 1, Month | Day)]
    public void PartialParseDateStr_Date_ReturnsItAndTheTextLeft(string text, string remaining, int year, int month, int day, int accuracy)
    {
        ((string Text, PythonStructTime? SourceTime, bool Matched) result, int contextAccuracy) =
            Evaluate(calendar => calendar.PartialParseDateStr(text, Source));

        Assert.AreEqual((remaining, (PythonStructTime?)(Source with { Year = year, Month = month, Day = day }), true), result);
        Assert.AreEqual(accuracy, contextAccuracy);
    }

    /// <summary>
    /// <c>_partialParseDateStr</c> lines 1453-1471: a time with a meridian before a dated date starts
    /// before the year ends, so the slice <c>s[mStart:mEnd]</c> is empty: nothing is parsed and the text
    /// is <c>chunk1</c> and all of <c>s</c> again.
    /// </summary>
    [TestMethod]
    public void PartialParseDateStr_TimeBeforeTheDate_EmptiesTheDate()
    {
        ((string, PythonStructTime?, bool) result, int accuracy) = Evaluate(calendar => calendar.PartialParseDateStr("5pm jan 1 2015", Source));

        Assert.AreEqual(("5pm 5pm jan 1 2015", (PythonStructTime?)Source, false), result);
        Assert.AreEqual(0, accuracy);
    }

    /// <summary><c>_partialParseDateStr</c> lines 1429-1481: text without a month name is returned as it is.</summary>
    [TestMethod]
    public void PartialParseDateStr_NoDate_ReturnsTheTextUnmatched()
    {
        ((string, PythonStructTime?, bool) result, _) = Evaluate(calendar => calendar.PartialParseDateStr("soon", Source));

        Assert.AreEqual(("soon", (PythonStructTime?)Source, false), result);
    }

    /// <summary>
    /// <c>inc</c> lines 1889-1938: whole months across month ends, year ends and leap years, the day
    /// held to the new month's last, and a fraction of a month as that fraction of its days.
    /// </summary>
    [TestMethod]
    [DataRow("2024-01-31T08:30:00", 1.0, null, "2024-02-29T08:30:00")]
    [DataRow("2023-01-31T00:00:00", 1.0, null, "2023-02-28T00:00:00")]
    [DataRow("2024-12-15T00:00:00", 1.0, null, "2025-01-15T00:00:00")]
    [DataRow("2024-01-10T00:00:00", -1.0, null, "2023-12-10T00:00:00")]
    [DataRow("2024-02-29T00:00:00", null, 1.0, "2025-02-28T00:00:00")]
    [DataRow("2024-03-31T00:00:00", 1.0, -1.0, "2023-04-30T00:00:00")]
    [DataRow("2024-01-01T00:00:00", 0.5, null, "2024-01-16T12:00:00")]
    [DataRow("2023-01-31T00:00:00", 1.5, null, "2023-03-14T00:00:00")]
    [DataRow("2024-05-05T07:00:00", null, null, "2024-05-05T07:00:00")]
    public void Inc_MonthsAndYears_ReturnsTheMovedDate(string source, double? month, double? year, string expected)
    {
        ParseDateTimeCalendar calendar = NewCalendar();

        DateTime moved = calendar.Inc(DateTime.Parse(source, System.Globalization.CultureInfo.InvariantCulture), month, year);

        Assert.AreEqual(DateTime.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), moved);
    }

    /// <summary>
    /// <c>inc</c>: <c>int()</c> of NaN and infinity (line 1911), a vast count whose float division
    /// leaves the month outside 1 to 12 so <c>dy &gt; None</c> fails (line 1931), a year outside 1 to
    /// 9999 (line 1933), and a fraction past the calendar (line 1937).
    /// </summary>
    [TestMethod]
    [DataRow("2024-01-15", double.NaN, "ValueError", "cannot convert float NaN to integer")]
    [DataRow("2024-01-15", double.PositiveInfinity, "OverflowError", "cannot convert float infinity to integer")]
    [DataRow("2024-01-15", 1e20, "TypeError", "'>' not supported between instances of 'int' and 'NoneType'")]
    [DataRow("2024-01-15", 1.2e11, "OverflowError", "year is out of range")]
    [DataRow("2024-01-15", 96000.0, "OverflowError", "year is out of range")]
    [DataRow("0001-03-01", -3.0, "OverflowError", "year is out of range")]
    [DataRow("9999-12-31", 0.5, "OverflowError", "date value out of range")]
    [DataRow("0001-01-01", -0.5, "OverflowError", "date value out of range")]
    public void Inc_OutOfRange_RaisesPythonsError(string source, double month, string typeName, string message)
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        DateTime start = DateTime.Parse(source, System.Globalization.CultureInfo.InvariantCulture);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => calendar.Inc(start, month));

        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    private static ParseDateTimeCalendar NewCalendar() =>
        new(new ParseDateTimeConstants(new PythonStructTimeTests.FixedTimeProvider(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero))),
            ParseDateTimeCalendar.VersionContextStyle);

    private static (T Result, int Accuracy) Evaluate<T>(Func<ParseDateTimeCalendar, T> parse)
    {
        ParseDateTimeCalendar calendar = NewCalendar();
        return calendar.RunInContext(context => (parse(calendar), context.Accuracy));
    }
}
