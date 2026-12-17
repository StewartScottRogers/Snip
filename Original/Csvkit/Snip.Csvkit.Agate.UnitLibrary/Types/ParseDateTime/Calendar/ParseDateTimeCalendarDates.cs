using System.Numerics;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.IsoDate;
using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Calendar;

/// <summary>
/// parsedatetime 2.6's date parsing in <c>Calendar</c> (<c>__init__.py</c>): <c>parseDate</c> and
/// <c>parseDateText</c> (lines 393-550), <c>_CalculateDOWDelta</c> (684-736), <c>_evalDateStr</c>,
/// <c>_evalDateStd</c>, <c>_evalDayStr</c> and <c>_evalWeekday</c> (1103-1179), the date, day and
/// weekday partial parses (1412-1604) and <c>inc</c> (1870-1938).
/// </summary>
public sealed partial class ParseDateTimeCalendar
{
    /// <summary><c>parseDate</c> line 441: the order of a date whose first number is past 31.</summary>
    private static readonly IReadOnlyList<string> YearFirstOrder = ["y", "m", "d"];

    /// <summary>
    /// <c>parseDate(dateString, sourceTime=None)</c>: a short-form date such as <c>05/28/2006</c> or
    /// <c>04.21</c>, its numbers placed by <c>dp_order</c> (or year first when the first is past 31)
    /// over the source time's; a date without a year that has already passed this year moves on by
    /// <c>YearParseStyle</c>, and a year under <c>BirthdayEpoch</c> gains 2000, one under 100 gains
    /// 1900. A valid date keeps the source's hour, minute, second, <c>wd</c>, <c>yd</c> and
    /// <c>isdst</c> and adds its accuracies to the open context; an invalid one gives
    /// <c>time.localtime()</c>. A year past a C int raises <c>OverflowError</c> where Python would put
    /// it in the tuple unchecked.
    /// </summary>
    /// <param name="dateString">The date text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>time.localtime()</c>.</param>
    /// <returns>The date as a <c>struct_time</c>.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> for a part that is not an integer.</exception>
    public PythonStructTime ParseDate(string dateString, PythonStructTime? sourceTime = null)
    {
        PythonStructTime source = sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        BigInteger[] v = SplitShortDate(dateString);
        Dictionary<string, BigInteger> d = new(StringComparer.Ordinal) { ["m"] = source.Month, ["d"] = source.Day, ["y"] = source.Year };
        List<int> accuracy = PlaceDateParts(v, d);
        BigInteger yr = BirthdayEpochYear(v[2] == -1 && HasPassed(source, d["m"], d["d"]) ? d["y"] + Ptc.YearParseStyle : d["y"]);
        BigInteger mth = d["m"];
        BigInteger dy = d["d"];
        return DateOrLocalTime(
            IsDayInMonth(dy, DaysInMonthOf(mth, yr)),
            context => context.UpdateAccuracy([.. accuracy]),
            () => source with { Year = FeedparserDates.ToCInt(yr), Month = (int)mth, Day = (int)dy });
    }

    /// <summary><c>parseDate</c> lines 441-450: each number found put in its <c>dp_order</c> place (year first past 31), and the accuracies they give.</summary>
    private List<int> PlaceDateParts(BigInteger[] v, Dictionary<string, BigInteger> d)
    {
        IReadOnlyList<string> dpOrder = v[0] <= 31 ? Ptc.Locale.DpOrder : YearFirstOrder;
        List<int> accuracy = [];
        for (int i = 0; i < 3; i++)
        {
            if (v[i] >= 0)
            {
                d[dpOrder[i]] = v[i];
                accuracy.Add(AccuracyOfDatePart(dpOrder[i]));
            }
        }

        return accuracy;
    }

    /// <summary>
    /// <c>with self.context() as ctx:</c> in <c>parseDate</c> and <c>parseDateText</c>: a valid date,
    /// its accuracy added to the new context, else <c>time.localtime()</c>.
    /// </summary>
    private PythonStructTime DateOrLocalTime(bool valid, Action<ParseDateTimeContext> updateAccuracy, Func<PythonStructTime> date) =>
        RunInContext(context =>
        {
            if (valid)
            {
                updateAccuracy(context);
                return date();
            }

            return PythonStructTime.LocalTime(Ptc.TimeProvider);
        });

    /// <summary><c>parseDate</c> line 445: whether the source's date is past the parsed month and day.</summary>
    private static bool HasPassed(PythonStructTime source, BigInteger month, BigInteger day) =>
        source.Month > month || (source.Month == month && source.Day > day);

    /// <summary><c>parseDate</c> lines 465-466 (the month already checked by <see cref="DaysInMonthOf"/>): whether the day lies in the month.</summary>
    private static bool IsDayInMonth(BigInteger day, int? daysInMonth) =>
        daysInMonth is int days && day > 0 && day <= days;

    /// <summary><c>_CalculateDOWDelta</c> lines 707-718: the week a bare weekday name lies in.</summary>
    private static int DowOffsetWithoutModifier(int wd, int wkdy, int style, bool currentDayStyle)
    {
        bool currentWeek = wkdy * style > wd * style || (currentDayStyle && wkdy == wd);
        return currentWeek ? 0 : OffsetOfStyle(style);
    }

    /// <summary><c>_CalculateDOWDelta</c> lines 713-718: last (-1) or next (1) week for those styles, else this week.</summary>
    private static int OffsetOfStyle(int style) => style is -1 or 1 ? style : 0;

    /// <summary>
    /// <c>parseDateText(dateString, sourceTime=None)</c>: a long-form date such as
    /// <c>May 31st, 2006</c>, <c>Jan 1st</c> or <c>July 2006</c>, lowered and read by
    /// <c>CRE_DATE3</c>; a missing day is 1, and a missing year is the source's, moved on by
    /// <c>YearParseStyle</c> when the day has already passed this year. A valid date keeps the
    /// source's other fields and adds its accuracies (<c>'month'</c>, <c>'day'</c>, <c>'year'</c>) to
    /// the open context; an invalid day gives <c>time.localtime()</c>.
    /// </summary>
    /// <param name="dateString">The date text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/> for <c>time.localtime()</c>.</param>
    /// <returns>The date as a <c>struct_time</c>.</returns>
    /// <exception cref="PythonException">
    /// <c>AttributeError</c> (<c>m.group</c> on <c>None</c>) when <c>CRE_DATE3</c> finds no date.
    /// </exception>
    public PythonStructTime ParseDateText(string dateString, PythonStructTime? sourceTime = null)
    {
        PythonStructTime source = sourceTime ?? PythonStructTime.LocalTime(Ptc.TimeProvider);
        string s = PythonStrings.Lower(dateString);
        Match m = Ptc.Compiled("CRE_DATE3").Match(s);
        if (!m.Success)
        {
            throw new PythonException("AttributeError", "'NoneType' object has no attribute 'group'");
        }

        int mth = Ptc.Locale.MonthOffsets[m.Groups["mthname"].Value];
        List<string> accuracy = ["month"];
        int dy = 1;
        if (m.Groups["day"].Success)
        {
            dy = DigitsToInt(m.Groups["day"].Value);
            accuracy.Add("day");
        }

        int yr = YearOfDateText(m.Groups["year"], mth, dy, source, accuracy);
        return DateOrLocalTime(
            dy > 0 && dy <= Ptc.DaysInMonth(mth, yr),
            context => context.UpdateAccuracy([.. accuracy]),
            () => source with { Year = yr, Month = mth, Day = dy });
    }

    /// <summary>
    /// <c>parseDateText</c> lines 523-536: the year found (by the birthday epoch, with year accuracy),
    /// else the source's, moved on by <c>YearParseStyle</c> when the month and day have passed.
    /// </summary>
    private int YearOfDateText(Group year, int mth, int dy, PythonStructTime source, List<string> accuracy)
    {
        if (year.Success)
        {
            accuracy.Add("year");
            return (int)BirthdayEpochYear(DigitsToInt(year.Value));
        }

        bool passed = mth < source.Month || (mth == source.Month && dy < source.Day);
        return passed ? source.Year + Ptc.YearParseStyle : source.Year;
    }

    /// <summary>
    /// <c>_CalculateDOWDelta(wd, wkdy, offset, style, currentDayStyle)</c>: the days from weekday
    /// <paramref name="wd"/> to weekday <paramref name="wkdy"/>. An <paramref name="offset"/> of 2 (no
    /// modifier) stays in this week when the parsed day lies ahead in <paramref name="style"/>'s
    /// direction or is today under <paramref name="currentDayStyle"/>, else moves a week by a
    /// <paramref name="style"/> of -1 or 1; then a delta past a week the wrong way is pulled back by 7.
    /// </summary>
    /// <param name="wd">The source's day of the week, 0 for Monday.</param>
    /// <param name="wkdy">The parsed day of the week.</param>
    /// <param name="offset">-1 last week, 0 this week, 1 next week, 2 no modifier.</param>
    /// <param name="style">Normally <c>DOWParseStyle</c>.</param>
    /// <param name="currentDayStyle">Normally <c>CurrentDOWParseStyle</c>.</param>
    /// <returns>The day delta.</returns>
    public static int CalculateDowDelta(int wd, int wkdy, int offset, int style, bool currentDayStyle)
    {
        int diffBase = wkdy - wd;
        if (offset == 2)
        {
            offset = DowOffsetWithoutModifier(wd, wkdy, style, currentDayStyle);
        }

        int diff = diffBase + (7 * offset);
        if (style == 1 && diff < -7)
        {
            diff += 7;
        }
        else if (style == -1 && diff > 7)
        {
            diff -= 7;
        }

        return diff;
    }

    /// <summary>
    /// <c>_evalDateStr(datetimeString, sourceTime)</c>: <see cref="EvalDT"/> of the text, then
    /// <see cref="ParseDateText"/> of it stripped. Runs inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseDateStr"/> found.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The date.</returns>
    public PythonStructTime EvalDateStr(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        return ParseDateText(s, EvalDT(datetimeString, sourceTime));
    }

    /// <summary>
    /// <c>_evalDateStd(datetimeString, sourceTime)</c>: <see cref="EvalDT"/> of the text, then
    /// <see cref="ParseDate"/> of it stripped. Runs inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseDateStd"/> found.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The date.</returns>
    public PythonStructTime EvalDateStd(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        return ParseDate(s, EvalDT(datetimeString, sourceTime));
    }

    /// <summary>
    /// <c>_evalDayStr(datetimeString, sourceTime)</c>: a day word (<c>today</c>, <c>tomorrow</c>,
    /// <c>yesterday</c>, any other offset 0) from the source's date at <c>StartHour</c>:00:00, with day
    /// accuracy. agate's <c>Constants</c> keeps <c>StartTimeFromSourceTime</c> false, so the source's
    /// own time of day is never used. Runs inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseDayStr"/> found.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The day's <c>timetuple()</c>.</returns>
    /// <exception cref="PythonException">
    /// <c>ValueError</c> for a source date <c>datetime</c> refuses; <c>OverflowError</c> past year 9999.
    /// </exception>
    public PythonStructTime EvalDayStr(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        PythonStructTime time = EvalDT(datetimeString, sourceTime);
        int offset = Ptc.Locale.DayOffsets.TryGetValue(s, out int dayOffset) ? dayOffset : 0;
        CurrentContext.UpdateAccuracy(ParseDateTimeContext.AccuracyDay);
        DateTime start = NewPythonDateTime(time.Year, time.Month, time.Day, Ptc.StartHour, 0, 0);
        return TimeTuple(AddPythonDays(start, offset));
    }

    /// <summary>
    /// <c>_evalWeekday(datetimeString, sourceTime)</c>: a weekday name, moved from the source time by
    /// <see cref="CalculateDowDelta"/> with no modifier, <c>DOWParseStyle</c> and
    /// <c>CurrentDOWParseStyle</c>, with day accuracy. Runs inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="datetimeString">The text <see cref="PartialParseWeekday"/> found.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The day's <c>timetuple()</c>.</returns>
    /// <exception cref="PythonException">
    /// <c>KeyError</c> for a name not in <c>WeekdayOffsets</c> (which holds only lower case);
    /// <c>ValueError</c> for a source <c>datetime</c> refuses; <c>OverflowError</c> past year 9999.
    /// </exception>
    public PythonStructTime EvalWeekday(string datetimeString, PythonStructTime? sourceTime)
    {
        string s = PythonStrings.Strip(datetimeString);
        PythonStructTime time = EvalDT(datetimeString, sourceTime);
        DateTime start = NewPythonDateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, time.Second);
        if (!Ptc.Locale.WeekdayOffsets.TryGetValue(s, out int wkdy))
        {
            throw new PythonException("KeyError", PythonText.Repr(s));
        }

        int qty = CalculateDowDelta(time.WeekDay, wkdy, 2, Ptc.DowParseStyle, Ptc.CurrentDowParseStyle);
        CurrentContext.UpdateAccuracy(ParseDateTimeContext.AccuracyDay);
        return TimeTuple(AddPythonDays(start, qty));
    }

    /// <summary>
    /// <c>_partialParseDateStr(s, sourceTime)</c>: the first <c>CRE_DATE3</c> date in the text, cut
    /// short where a following time's hours begin inside it, evaluated by <see cref="EvalDateStr"/>.
    /// Runs inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>
    /// The text left (the parts before and after the date joined by a space, or empty when the whole
    /// text was the date), the source time, and whether a non-empty date was found.
    /// </returns>
    public (string Text, PythonStructTime? SourceTime, bool Matched) PartialParseDateStr(string s, PythonStructTime? sourceTime)
    {
        string? parseStr = null;
        Match m = Ptc.Compiled("CRE_DATE3").Match(s);
        if (m.Success)
        {
            (parseStr, s) = SplitDateStr(m, s);
        }

        bool matched = !string.IsNullOrEmpty(parseStr);
        if (matched)
        {
            sourceTime = EvalDateStr(parseStr!, sourceTime);
        }

        return (s, sourceTime, matched);
    }

    /// <summary>
    /// <c>_partialParseDateStd(s, sourceTime)</c>: the first <c>CRE_DATE</c> date (such as
    /// <c>07/21/2006</c>) in the text, evaluated by <see cref="EvalDateStd"/>. Runs inside
    /// <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The text left, the source time, and whether a date was found.</returns>
    public (string Text, PythonStructTime? SourceTime, bool Matched) PartialParseDateStd(string s, PythonStructTime? sourceTime)
    {
        Match m = Ptc.Compiled("CRE_DATE").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        (string parseStr, string remaining) = SplitAround(m.Groups["date"], s);
        return (remaining, EvalDateStd(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_partialParseDayStr(s, sourceTime)</c>: the first <c>CRE_DAY</c> word (<c>today</c>,
    /// <c>tomorrow</c>, <c>yesterday</c>) in the text, evaluated by <see cref="EvalDayStr"/>. Runs
    /// inside <see cref="RunInContext{T}"/>.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The text left, the source time, and whether a day word was found.</returns>
    public (string Text, PythonStructTime? SourceTime, bool Matched) PartialParseDayStr(string s, PythonStructTime? sourceTime)
    {
        Match m = Ptc.Compiled("CRE_DAY").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        (string parseStr, string remaining) = SplitAround(m, s);
        return (remaining, EvalDayStr(parseStr, sourceTime), true);
    }

    /// <summary>
    /// <c>_partialParseWeekday(s, sourceTime)</c>: the first <c>CRE_WEEKDAY</c> name in the text,
    /// evaluated by <see cref="EvalWeekday"/> only while the open context has no date yet. Runs inside
    /// <see cref="RunInContext{T}"/>. Its test <c>s not in self.ptc.dayOffsets</c> is left out: no
    /// en_US day word (<c>today</c>, <c>tomorrow</c>, <c>yesterday</c>) holds a whole weekday name, so
    /// when <c>CRE_WEEKDAY</c> matches it is always true.
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="sourceTime">The base time, or <see langword="null"/>.</param>
    /// <returns>The text left, the source time, and whether a weekday was found.</returns>
    /// <exception cref="PythonException">A <c>RuntimeError</c> outside a context.</exception>
    public (string Text, PythonStructTime? SourceTime, bool Matched) PartialParseWeekday(string s, PythonStructTime? sourceTime)
    {
        ParseDateTimeContext context = CurrentContext;
        Match m = Ptc.Compiled("CRE_WEEKDAY").Match(s);
        if (!m.Success)
        {
            return (s, sourceTime, false);
        }

        (string parseStr, string remaining) = SplitAround(m, s);
        if (!context.HasDate)
        {
            sourceTime = EvalWeekday(parseStr, sourceTime);
        }

        return (remaining, sourceTime, true);
    }

    /// <summary>
    /// <c>inc(source, month=None, year=None)</c>: <paramref name="source"/> moved by whole and
    /// fractional months (a year being 12), the day held to the new month's last; a fraction of a
    /// month is that fraction of the new month's days, as <c>timedelta(days=...)</c> rounds it to the
    /// microsecond.
    /// </summary>
    /// <param name="source">The date to move.</param>
    /// <param name="month">The months, or <see langword="null"/> for none.</param>
    /// <param name="year">The years, or <see langword="null"/> for none.</param>
    /// <returns>The moved date.</returns>
    /// <exception cref="PythonException">
    /// <c>OverflowError('year is out of range')</c> outside years 1 to 9999, or for an infinite count;
    /// <c>ValueError</c> for a NaN count; <c>TypeError</c> when a vast count leaves the month outside 1
    /// to 12; <c>OverflowError('date value out of range')</c> when the fraction runs past the calendar.
    /// </exception>
    public DateTime Inc(DateTime source, double? month = null, double? year = null)
    {
        double months = (month ?? 0) + ((year ?? 0) * 12);
        BigInteger yr = source.Year;
        BigInteger mth = source.Month;
        int dy = source.Day;
        double subMi = 0.0;
        int maxDay = 0;
        if (months != 0)
        {
            BigInteger mi = PythonFloatToInt(months);
            subMi = months - (double)mi;
            BigInteger y = PythonFloatToInt((double)mi / 12.0);
            (y, mth) = WrapMonth(y, mth + (mi - (y * 12)));
            yr += y;
            maxDay = DaysInMonthOf(mth, yr)
                ?? throw new PythonException("TypeError", "'>' not supported between instances of 'int' and 'NoneType'");
            dy = Math.Min(dy, maxDay);
        }

        if (yr > DateTime.MaxValue.Year || yr < DateTime.MinValue.Year)
        {
            throw new PythonException("OverflowError", "year is out of range");
        }

        DateTime d = new DateTime((int)yr, (int)mth, dy, 0, 0, 0, source.Kind).Add(source.TimeOfDay);
        return subMi != 0 ? AddFloatDays(d, subMi * maxDay) : d;
    }

    /// <summary><c>parseDate</c> lines 420-434: the numbers before, between and after the two date separators, -1 for each missing.</summary>
    private BigInteger[] SplitShortDate(string dateString)
    {
        BigInteger v1 = -1;
        BigInteger v3 = -1;
        BigInteger v2;
        string s = dateString;
        Regex date2 = Ptc.Compiled("CRE_DATE2");
        Match m = date2.Match(s);
        if (m.Success)
        {
            v1 = PythonInt(s[..m.Index]);
            s = s[(m.Index + 1)..];
        }

        m = date2.Match(s);
        if (m.Success)
        {
            v2 = PythonInt(s[..m.Index]);
            v3 = PythonInt(s[(m.Index + 1)..]);
        }
        else
        {
            v2 = PythonInt(PythonStrings.Strip(s));
        }

        return [v1, v2, v3];
    }

    /// <summary><c>parseDate</c> lines 448-450: the accuracy a <c>dp_order</c> letter gives.</summary>
    private static int AccuracyOfDatePart(string part) => part switch
    {
        "m" => ParseDateTimeContext.AccuracyMonth,
        "d" => ParseDateTimeContext.AccuracyDay,
        _ => ParseDateTimeContext.AccuracyYear,
    };

    /// <summary>The birthday epoch constraint: a year under <c>BirthdayEpoch</c> gains 2000, one under 100 gains 1900.</summary>
    private BigInteger BirthdayEpochYear(BigInteger yr)
    {
        if (yr < Ptc.BirthdayEpoch)
        {
            return yr + 2000;
        }

        return yr < 100 ? yr + 1900 : yr;
    }

    /// <summary>
    /// <c>self.ptc.daysInMonth(mth, yr)</c> on Python ints: <see langword="null"/> (None) for a month
    /// outside 1 to 12; a year past a C int is read by a year 400 apart from 2000 by the same amount,
    /// which <c>calendar.isleap</c> answers alike.
    /// </summary>
    private int? DaysInMonthOf(BigInteger month, BigInteger year)
    {
        if (month <= 0 || month > 12)
        {
            return null;
        }

        bool fitsInt = BigInteger.Abs(year) <= int.MaxValue;
        return Ptc.DaysInMonth((int)month, fitsInt ? (int)year : (int)(year % 400) + 2000);
    }

    /// <summary><c>int(text)</c> on a <c>str</c>: surrounding whitespace dropped, else <c>ValueError</c>.</summary>
    private static BigInteger PythonInt(string text) =>
        FeedparserDates.ParsePythonInt(PythonStrings.Strip(text))
        ?? throw new PythonException("ValueError", "invalid literal for int() with base 10: " + PythonText.Repr(text));

    /// <summary><c>int()</c> of digits a pattern matched as <c>\d</c>.</summary>
    private static int DigitsToInt(string digits) => (int)FeedparserDates.ParsePythonInt(digits)!.Value;

    /// <summary><c>int(x)</c> on a float: truncated, <c>ValueError</c> for NaN, <c>OverflowError</c> for an infinity.</summary>
    private static BigInteger PythonFloatToInt(double value)
    {
        if (double.IsNaN(value))
        {
            throw new PythonException("ValueError", "cannot convert float NaN to integer");
        }

        return double.IsInfinity(value)
            ? throw new PythonException("OverflowError", "cannot convert float infinity to integer")
            : new BigInteger(Math.Truncate(value));
    }

    /// <summary><c>inc</c> lines 1918-1923: a month before January or past December moves the year.</summary>
    private static (BigInteger Years, BigInteger Month) WrapMonth(BigInteger y, BigInteger mth)
    {
        if (mth < 1)
        {
            return (y - 1, mth + 12);
        }

        return mth > 12 ? (y + 1, mth - 12) : (y, mth);
    }

    /// <summary>
    /// <c>d += timedelta(days=days)</c>: the days rounded half to even to the microsecond, as CPython's
    /// <c>timedelta</c> rounds a float, raising <c>OverflowError</c> past the calendar.
    /// </summary>
    private static DateTime AddFloatDays(DateTime d, double days)
    {
        long microseconds = (long)Math.Round(days * 86_400_000_000.0, MidpointRounding.ToEven);
        long ticks = d.Ticks + (microseconds * TimeSpan.TicksPerMicrosecond);
        return ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks
            ? throw new PythonException("OverflowError", "date value out of range")
            : new DateTime(ticks, d.Kind);
    }

    /// <summary><c>datetime.datetime(yr, mth, dy, hr, mn, sec)</c>, checked as <c>datetime</c> checks it.</summary>
    private static DateTime NewPythonDateTime(int year, int month, int day, int hour, int minute, int second)
    {
        DateOnly date = PythonDateTimeArguments.CheckDate(year, month, day);
        PythonDateTimeArguments.CheckTime(hour, minute, second, 0);
        return date.ToDateTime(new TimeOnly(hour, minute, second));
    }

    /// <summary><c>start + datetime.timedelta(days=days)</c>, raising <c>OverflowError</c> past the calendar.</summary>
    private static DateTime AddPythonDays(DateTime start, long days) =>
        PythonDateTimeArguments.AddDays(DateOnly.FromDateTime(start), days).ToDateTime(TimeOnly.FromDateTime(start));

    /// <summary>A naive <c>datetime.timetuple()</c>: <c>wd</c> 0 for Monday and <c>isdst</c> -1.</summary>
    private static PythonStructTime TimeTuple(DateTime value) => new(
        value.Year, value.Month, value.Day, value.Hour, value.Minute, value.Second,
        ((int)value.DayOfWeek + 6) % 7, value.DayOfYear, -1);

    /// <summary>
    /// <c>_partialParseDateStr</c> lines 1443-1477: the date text and the text left. A following time
    /// (<c>CRE_TIMEHMS2</c> with a year, else <c>CRE_TIMEHMS</c> without one) whose hours begin before
    /// the year ends cuts the date there, as Python's slice does even when that leaves it empty.
    /// </summary>
    private (string ParseStr, string Remaining) SplitDateStr(Match m, string s)
    {
        Group date = m.Groups["date"];
        if (date.Value == s)
        {
            return (s, string.Empty);
        }

        int mStart = date.Index;
        int mEnd = date.Index + date.Length;
        Match? mm = TimeAfterDate(s, m.Groups["year"].Success);
        if (mm is not null && mm.Groups["hours"].Index < GroupEnd(m.Groups["year"]))
        {
            mEnd = mm.Groups["hours"].Index;
        }

        string parseStr = mEnd > mStart ? s[mStart..mEnd] : string.Empty;
        return (parseStr, s[..mStart] + " " + s[mEnd..]);
    }

    /// <summary><c>_partialParseDateStr</c> lines 1449-1462: the time that follows a date, or <see langword="null"/> when <c>fTime</c> stays false.</summary>
    private Match? TimeAfterDate(string s, bool hasYear)
    {
        Match mm = Ptc.Compiled("CRE_TIMEHMS2").Match(s);
        if (mm.Success && hasYear)
        {
            return mm;
        }

        mm = Ptc.Compiled("CRE_TIMEHMS").Match(s);
        return mm.Success && !hasYear ? mm : null;
    }

    /// <summary><c>m.end(group)</c>: where the group's last capture ends, -1 when it took no part.</summary>
    private static int GroupEnd(Group group) => group.Success ? group.Index + group.Length : -1;

    /// <summary>The partial parses' split: the whole text and nothing left, or the found text and the parts around it joined by a space.</summary>
    private static (string ParseStr, string Remaining) SplitAround(Group found, string s) =>
        found.Value == s
            ? (s, string.Empty)
            : (found.Value, s[..found.Index] + " " + s[(found.Index + found.Length)..]);
}
