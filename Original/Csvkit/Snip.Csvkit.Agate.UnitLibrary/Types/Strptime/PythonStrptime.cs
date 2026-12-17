using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// CPython 3.14's <c>datetime.datetime.strptime</c> and <c>datetime.date.strptime</c>, which call
/// <c>Lib/_strptime.py</c>'s <c>_strptime_datetime_datetime</c> and <c>_strptime_datetime_date</c>
/// over <c>_strptime</c>, in the C locale. Each failure is the <c>ValueError</c> CPython raises.
/// </summary>
public static class PythonStrptime
{
    private const long MicrosecondsPerDay = 86_400_000_000L;

    /// <summary>
    /// Ports <c>_strptime_datetime_datetime</c> (lines 812-822): the parsed fields as a
    /// <c>datetime</c>, aware with a fixed offset when the format has <c>%z</c>.
    /// </summary>
    /// <param name="dataString">The text to parse.</param>
    /// <param name="format">The <c>strptime</c> format.</param>
    /// <param name="localeTime">The locale; <see cref="StrptimeLocaleTime.Utc"/> when omitted.</param>
    /// <returns>The date and time.</returns>
    /// <exception cref="PythonException">The <c>ValueError</c> (or <c>re.PatternError</c>) CPython raises.</exception>
    public static PythonDateTime ParseDateTime(string dataString, string format, StrptimeLocaleTime? localeTime = null)
    {
        StrptimeResult result = Parse(dataString, format, localeTime);
        TimeSpan? offset = result.GmtOffset is int gmtOffset ? ParseTz(gmtOffset, result.GmtOffsetFraction) : null;
        DateOnly date = StrptimeCalendar.Date(result.Year, result.Month, result.Day);
        StrptimeCalendar.CheckSecond(result.Second);
        DateTime value = date.ToDateTime(new TimeOnly(result.Hour, result.Minute, result.Second))
            .AddTicks(result.Fraction * (TimeSpan.TicksPerMillisecond / 1000));
        return new PythonDateTime(value, offset);
    }

    /// <summary>Ports <c>_strptime_datetime_date</c> (lines 786-791): the parsed year, month and day as a <c>date</c>.</summary>
    /// <param name="dataString">The text to parse.</param>
    /// <param name="format">The <c>strptime</c> format.</param>
    /// <param name="localeTime">The locale; <see cref="StrptimeLocaleTime.Utc"/> when omitted.</param>
    /// <returns>The date.</returns>
    /// <exception cref="PythonException">The <c>ValueError</c> (or <c>re.PatternError</c>) CPython raises.</exception>
    public static PythonDate ParseDate(string dataString, string format, StrptimeLocaleTime? localeTime = null)
    {
        StrptimeResult result = Parse(dataString, format, localeTime);
        return new PythonDate(StrptimeCalendar.Date(result.Year, result.Month, result.Day));
    }

    /// <summary>
    /// Ports <c>_strptime</c> (lines 516-777): matches the text against the format's expression,
    /// reads each directive's group, then fills in the defaults and the fields one implies.
    /// </summary>
    /// <param name="dataString">The text to parse.</param>
    /// <param name="format">The <c>strptime</c> format.</param>
    /// <param name="localeTime">The locale; <see cref="StrptimeLocaleTime.Utc"/> when omitted.</param>
    /// <returns>The time tuple, <c>fraction</c> and <c>gmtoff_fraction</c>.</returns>
    /// <exception cref="PythonException">The <c>ValueError</c> (or <c>re.PatternError</c>) CPython raises.</exception>
    public static StrptimeResult Parse(string dataString, string format, StrptimeLocaleTime? localeTime = null)
    {
        ArgumentNullException.ThrowIfNull(dataString);
        ArgumentNullException.ThrowIfNull(format);
        StrptimeLocaleTime locale = localeTime ?? StrptimeLocaleTime.Utc;
        (Regex expression, IReadOnlyList<string> groupNames) = Compile(locale.TimeRE, format);
        Match found = expression.Match(dataString);
        if (!found.Success)
        {
            throw ValueError($"time data {PythonText.Repr(dataString)} does not match format {PythonText.Repr(format)}");
        }

        if (found.Length != dataString.Length)
        {
            throw ValueError($"unconverted data remains: {dataString[found.Length..]}");
        }

        Dictionary<string, string> foundDict = groupNames.ToDictionary(name => name, name => found.Groups[name].Value, StringComparer.Ordinal);
        StrptimeFields fields = new();
        foreach (string groupKey in groupNames)
        {
            fields.Set(groupKey, foundDict, locale);
        }

        CheckIsoDirectives(fields);
        return Resolve(fields, foundDict.GetValueOrDefault("Z"));
    }

    /// <summary>
    /// Ports the <c>_TimeRE_cache.compile(format)</c> call and its <c>KeyError</c> handler: a stray
    /// <c>%</c> or a bad directive becomes a <c>ValueError</c> quoting the format.
    /// </summary>
    private static (Regex Expression, IReadOnlyList<string> GroupNames) Compile(StrptimeTimeRE timeRE, string format)
    {
        try
        {
            return timeRE.Compile(format);
        }
        catch (KeyNotFoundException error)
        {
            string badDirective = error.Message.Replace(@"\s", string.Empty, StringComparison.Ordinal);
            if (badDirective.Length == 0)
            {
                throw ValueError($"stray % in format '{format}'");
            }

            int backslash = badDirective.IndexOf('\\', StringComparison.Ordinal);
            badDirective = backslash < 0 ? badDirective : badDirective.Remove(backslash, 1);
            throw ValueError($"'{badDirective}' is a bad directive in format '{format}'");
        }
    }

    /// <summary>Ports the "cases where ambiguities arise" checks of <c>%G</c> and <c>%V</c> (lines 715-735).</summary>
    private static void CheckIsoDirectives(StrptimeFields fields)
    {
        if (fields.IsoYear is not null)
        {
            CheckIsoYear(fields);
        }
        else if (fields.IsoWeek is not null)
        {
            throw IsoWeekWithoutIsoYear(fields);
        }
    }

    /// <summary>Ports the <c>if iso_year is not None</c> branch (lines 717-724).</summary>
    private static void CheckIsoYear(StrptimeFields fields)
    {
        if (fields.Julian is not null)
        {
            throw ValueError($"Day of the year directive '%j' is not compatible with ISO year directive '%G'. Use '%Y' instead.");
        }

        if (fields.IsoWeek is null || fields.Weekday is null)
        {
            throw ValueError($"ISO year directive '%G' must be used with the ISO week directive '%V' and a weekday directive ('%A', '%a', '%w', or '%u').");
        }
    }

    /// <summary>Ports the <c>elif iso_week is not None</c> branch (lines 725-735).</summary>
    private static PythonException IsoWeekWithoutIsoYear(StrptimeFields fields) =>
        fields.Year is null || fields.Weekday is null
            ? ValueError($"ISO week directive '%V' must be used with the ISO year directive '%G' and a weekday directive ('%A', '%a', '%w', or '%u').")
            : ValueError($"ISO week directive '%V' is incompatible with the year directive '%Y'. Use the ISO year '%G' instead.");

    /// <summary>
    /// Ports lines 737-777: the 1900 default year (1904 while computing a February 29th, then 1900
    /// again), the day of the year from <c>%U</c>/<c>%W</c> or the ISO calendar, and the date and
    /// weekday it implies.
    /// </summary>
    private static StrptimeResult Resolve(StrptimeFields fields, string? tzName)
    {
        bool leapYearFix = DefaultYear(fields);
        if (fields.Julian is null && fields.Weekday is int weekday)
        {
            JulianFromWeek(fields, weekday);
        }

        (DateOnly date, int julian) = DateAndJulian(fields);
        int resolvedWeekday = fields.Weekday ?? StrptimeCalendar.Weekday(date);
        return new StrptimeResult(
            leapYearFix ? 1900 : date.Year, date.Month, date.Day, fields.Hour, fields.Minute, fields.Second,
            resolvedWeekday, julian, fields.Tz, tzName, fields.GmtOffset, fields.Fraction, fields.GmtOffsetFraction);
    }

    /// <summary>Ports <c>if year is None</c> (lines 737-743): 1904 for February 29th, else 1900.</summary>
    /// <returns>Whether the year is the leap year fix, set back to 1900 at the end.</returns>
    private static bool DefaultYear(StrptimeFields fields)
    {
        bool leapYearFix = fields.Year is null && fields.Month == 2 && fields.Day == 29;
        fields.Year ??= leapYearFix ? 1904 : 1900;
        return leapYearFix;
    }

    /// <summary>Ports <c>if julian is None: ... else: ...</c> (lines 762-771): the date and day of the year.</summary>
    private static (DateOnly Date, int Julian) DateAndJulian(StrptimeFields fields) =>
        fields.Julian is int knownJulian
            ? (DateFromJulian(fields.Year!.Value, knownJulian), knownJulian)
            : JulianFromDate(fields.Year!.Value, fields.Month, fields.Day);

    /// <summary>Ports the <c>else</c> of <c>if julian is None</c> (lines 767-771): <c>date.fromordinal</c>.</summary>
    private static DateOnly DateFromJulian(int year, int julian) =>
        StrptimeCalendar.FromOrdinal(julian - 1 + StrptimeCalendar.ToOrdinal(StrptimeCalendar.Date(year, 1, 1)));

    /// <summary>Ports <c>if julian is None</c> (lines 762-766): the day of the year from the date.</summary>
    private static (DateOnly Date, int Julian) JulianFromDate(int year, int month, int day)
    {
        DateOnly date = StrptimeCalendar.Date(year, month, day);
        return (date, StrptimeCalendar.ToOrdinal(date) - StrptimeCalendar.ToOrdinal(StrptimeCalendar.Date(year, 1, 1)) + 1);
    }

    /// <summary>
    /// Ports the <c>if julian is None and weekday is not None</c> block (lines 747-761): the day of
    /// the year from the week number, or the year, month and day from the ISO calendar.
    /// </summary>
    private static void JulianFromWeek(StrptimeFields fields, int weekday)
    {
        int year = fields.Year!.Value;
        if (fields.WeekOfYear is int weekOfYear)
        {
            int julian = CalcJulianFromUOrW(year, weekOfYear, weekday, fields.WeekOfYearStart == 0);
            StepBackBeforeJanuaryFirst(fields, year, julian);
        }
        else if (fields.IsoYear is int isoYear)
        {
            // CheckIsoDirectives has refused an ISO year without an ISO week.
            DateOnly date = StrptimeCalendar.FromIsoCalendar(isoYear, fields.IsoWeek!.Value, weekday + 1);
            (fields.Year, fields.Month, fields.Day) = (date.Year, date.Month, date.Day);
        }
    }

    /// <summary>
    /// Ports <c>if julian is not None and julian &lt;= 0</c> (lines 757-760): a day of the year before
    /// January 1st is counted from the previous year.
    /// </summary>
    private static void StepBackBeforeJanuaryFirst(StrptimeFields fields, int year, int julian)
    {
        if (julian > 0)
        {
            fields.Julian = julian;
            return;
        }

        fields.Year = year - 1;
        fields.Julian = julian + (StrptimeCalendar.IsLeap(year - 1) ? 366 : 365);
    }

    /// <summary>Ports <c>_calc_julian_from_U_or_W</c> (lines 495-513).</summary>
    private static int CalcJulianFromUOrW(int year, int weekOfYear, int dayOfWeek, bool weekStartsMonday)
    {
        int firstWeekday = StrptimeCalendar.Weekday(StrptimeCalendar.Date(year, 1, 1));
        if (!weekStartsMonday)
        {
            firstWeekday = (firstWeekday + 1) % 7;
            dayOfWeek = (dayOfWeek + 1) % 7;
        }

        int week0Length = (7 - firstWeekday) % 7;
        return weekOfYear == 0
            ? 1 + dayOfWeek - firstWeekday
            : 1 + week0Length + (7 * (weekOfYear - 1)) + dayOfWeek;
    }

    /// <summary>
    /// Ports <c>_parse_tz</c> (lines 793-798): <c>timezone(timedelta(seconds=gmtoff,
    /// microseconds=gmtoff_fraction))</c>, which refuses a day or more (<c>new_timezone</c>).
    /// </summary>
    private static TimeSpan ParseTz(int gmtOffset, int gmtOffsetFraction)
    {
        long microseconds = (gmtOffset * 1_000_000L) + gmtOffsetFraction;
        if (Math.Abs(microseconds) >= MicrosecondsPerDay)
        {
            throw ValueError($"offset must be a timedelta strictly between -timedelta(hours=24) and timedelta(hours=24), not {TimeDeltaRepr(microseconds)}");
        }

        return TimeSpan.FromTicks(microseconds * (TimeSpan.TicksPerMillisecond / 1000));
    }

    /// <summary>
    /// Ports <c>delta_repr</c>: <c>datetime.timedelta(days=…, seconds=…, microseconds=…)</c> with the
    /// normalised fields that are not zero.
    /// </summary>
    private static string TimeDeltaRepr(long microseconds)
    {
        long days = (long)Math.Floor(microseconds / (double)MicrosecondsPerDay);
        long rest = microseconds - (days * MicrosecondsPerDay);
        (string Name, long Value)[] fields = [("days", days), ("seconds", rest / 1_000_000L), ("microseconds", rest % 1_000_000L)];
        IEnumerable<string> parts = fields.Where(field => field.Value != 0)
            .Select(field => string.Create(CultureInfo.InvariantCulture, $"{field.Name}={field.Value}"));
        return "datetime.timedelta(" + string.Join(", ", parts) + ")";
    }

    private static PythonException ValueError(FormattableString message) =>
        new("ValueError", message.ToString(CultureInfo.InvariantCulture));
}
