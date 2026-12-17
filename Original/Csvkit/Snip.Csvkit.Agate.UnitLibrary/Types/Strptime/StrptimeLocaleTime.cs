namespace Snip.Csvkit.Agate.Types.Strptime;

/// <summary>
/// CPython 3.14's <c>_strptime.LocaleTime</c> (<c>Lib/_strptime.py</c> lines 68-337) as it stands in
/// the C locale, which csvkit never changes: the English names <c>calendar</c> gives, <c>am</c> and
/// <c>pm</c>, no alternative digits, and the <c>%c</c>, <c>%x</c>, <c>%X</c> and <c>%r</c> formats
/// <c>__calc_date_time</c> derives from the C library's <c>strftime</c>. The time zone names come from
/// <c>time.tzname</c> and <c>time.daylight</c>, so they are given (ADR-0096).
/// </summary>
public sealed class StrptimeLocaleTime
{
    /// <summary>Creates the C locale with the time zone names <c>time.tzname</c> would hold.</summary>
    /// <param name="standardName">The standard time zone name, <c>time.tzname[0]</c>.</param>
    /// <param name="daylightName">The daylight saving name, <c>time.tzname[1]</c>.</param>
    /// <param name="daylight">Whether the zone has daylight saving time, <c>time.daylight</c>.</param>
    public StrptimeLocaleTime(string standardName, string daylightName, bool daylight)
    {
        ArgumentNullException.ThrowIfNull(standardName);
        ArgumentNullException.ThrowIfNull(daylightName);
        StandardName = standardName;
        DaylightName = daylightName;
        Daylight = daylight;
        NoSavingZones = ["utc", "gmt", Values.PythonStrings.Lower(standardName)];
        SavingZones = daylight ? [Values.PythonStrings.Lower(daylightName)] : [];
        timeRE = new Lazy<StrptimeTimeRE>(() => new StrptimeTimeRE(this));
    }

    private readonly Lazy<StrptimeTimeRE> timeRE;

    /// <summary>Gets the <c>TimeRE</c> built for this locale, as <c>_TimeRE_cache</c> holds it.</summary>
    internal StrptimeTimeRE TimeRE => timeRE.Value;

    /// <summary>Gets the C locale with a UTC clock, <c>time.tzname == ('UTC', 'UTC')</c> (ADR-0096).</summary>
    public static StrptimeLocaleTime Utc { get; } = new("UTC", "UTC", daylight: false);

    /// <summary>Gets <c>a_weekday</c>: <c>calendar.day_abbr</c> lowered, Monday first.</summary>
    public static IReadOnlyList<string> AbbreviatedWeekdays { get; } = ["mon", "tue", "wed", "thu", "fri", "sat", "sun"];

    /// <summary>Gets <c>f_weekday</c>: <c>calendar.day_name</c> lowered, Monday first.</summary>
    public static IReadOnlyList<string> FullWeekdays { get; } = ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];

    /// <summary>Gets <c>a_month</c>: <c>calendar.month_abbr</c> lowered, with the empty name at index 0.</summary>
    public static IReadOnlyList<string> AbbreviatedMonths { get; } =
        ["", "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    /// <summary>Gets <c>f_month</c>: <c>calendar.month_name</c> lowered, with the empty name at index 0.</summary>
    public static IReadOnlyList<string> FullMonths { get; } =
        ["", "january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december"];

    /// <summary>Gets <c>am_pm</c>: <c>strftime("%p")</c> at hours 1 and 22, lowered.</summary>
    public static IReadOnlyList<string> AmPm { get; } = ["am", "pm"];

    /// <summary>
    /// Gets <c>LC_date_time</c>: the C locale's <c>%c</c>, <c>"wed mar 17 22:44:55 1999"</c>, with the
    /// weekday, month and numbers replaced by their directives.
    /// </summary>
    public static string DateTimeFormat => "%a %b %d %H:%M:%S %Y";

    /// <summary>Gets <c>LC_date</c>: the C locale's <c>%x</c>, <c>"03/17/99"</c>, as directives.</summary>
    public static string DateFormat => "%m/%d/%y";

    /// <summary>Gets <c>LC_time</c>: the C locale's <c>%X</c>, <c>"22:44:55"</c>, as directives.</summary>
    public static string TimeFormat => "%H:%M:%S";

    /// <summary>Gets <c>LC_time_ampm</c>: the C locale's <c>%r</c>, <c>"10:44:55 pm"</c>, as directives.</summary>
    public static string TimeAmPmFormat => "%I:%M:%S %p";

    /// <summary>Gets <c>time.tzname[0]</c>.</summary>
    public string StandardName { get; }

    /// <summary>Gets <c>time.tzname[1]</c>.</summary>
    public string DaylightName { get; }

    /// <summary>Gets <c>time.daylight</c>.</summary>
    public bool Daylight { get; }

    /// <summary>Gets <c>timezone[0]</c>: <c>utc</c>, <c>gmt</c> and the standard name, lowered.</summary>
    public IReadOnlyList<string> NoSavingZones { get; }

    /// <summary>Gets <c>timezone[1]</c>: the daylight name, lowered, when the zone has daylight time.</summary>
    public IReadOnlyList<string> SavingZones { get; }
}
