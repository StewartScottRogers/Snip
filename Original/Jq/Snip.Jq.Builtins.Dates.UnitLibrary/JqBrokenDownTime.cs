using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The C library's <c>struct tm</c>: a date and time split into fields, as jq passes it between its date builtins.
/// Fields keep C's conventions (years since 1900, months from 0) and any value, in range or not.
/// </summary>
internal sealed class JqBrokenDownTime
{
    /// <summary>Gets or sets <c>tm_year</c>, the years since 1900.</summary>
    public int Year { get; set; }

    /// <summary>Gets or sets <c>tm_mon</c>, the month from 0 for January.</summary>
    public int Month { get; set; }

    /// <summary>Gets or sets <c>tm_mday</c>, the day of the month from 1.</summary>
    public int Day { get; set; }

    /// <summary>Gets or sets <c>tm_hour</c>.</summary>
    public int Hour { get; set; }

    /// <summary>Gets or sets <c>tm_min</c>.</summary>
    public int Minute { get; set; }

    /// <summary>Gets or sets <c>tm_sec</c>.</summary>
    public int Second { get; set; }

    /// <summary>Gets or sets <c>tm_wday</c>, the day of the week from 0 for Sunday.</summary>
    public int WeekDay { get; set; }

    /// <summary>Gets or sets <c>tm_yday</c>, the day of the year from 0.</summary>
    public int YearDay { get; set; }

    /// <summary>Gets or sets a value indicating whether the time is daylight saving time (<c>tm_isdst &gt; 0</c>).</summary>
    public bool IsDaylightSaving { get; set; }

    /// <summary>
    /// Gets or sets the offset from UTC a conversion found, which <c>%z</c> writes; the Windows and macOS
    /// <c>strftime</c> write it only while <see cref="IsDaylightSaving"/> is set, and otherwise the zone's standard offset.
    /// </summary>
    public TimeSpan UtcOffset { get; set; }

    /// <summary>Gets or sets <c>tm_zone</c>, the zone name <c>%Z</c> writes on Linux and macOS.</summary>
    public string ZoneName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a conversion found which offset applies. While it did not
    /// (<c>tm_isdst</c> is -1), <c>%z</c> and <c>%Z</c> write nothing on Linux and macOS.
    /// </summary>
    public bool IsZoneKnown { get; set; } = true;

    /// <summary>Gets the year as written (2015 for a <see cref="Year"/> of 115).</summary>
    public long FullYear => Year + 1900L;

    /// <summary>Gets <see cref="FullYear"/> as C's <c>tm_year + 1900</c> gives it, wrapping past the last <see cref="int"/>.</summary>
    public int WrittenYear => unchecked(Year + 1900);

    /// <summary>
    /// Gets the broken-down time of a point on the UTC time line: fields in range, with the day of the week and of
    /// the year.
    /// </summary>
    /// <param name="seconds">Seconds since 1970-01-01T00:00:00, any value whose year fits an <see cref="int"/>.</param>
    /// <returns>The fields.</returns>
    public static JqBrokenDownTime FromSeconds(long seconds)
    {
        long days = JqCalendar.FloorDivide(seconds, JqCalendar.SecondsPerDay);
        int secondOfDay = (int)(seconds - (days * JqCalendar.SecondsPerDay));
        (long year, int month, int day) = JqCalendar.CivilFromDays(days);
        return new JqBrokenDownTime
        {
            Year = (int)(year - 1900),
            Month = month - 1,
            Day = day,
            Hour = secondOfDay / 3600,
            Minute = secondOfDay / 60 % 60,
            Second = secondOfDay % 60,
            WeekDay = JqCalendar.DayOfWeek(days),
            YearDay = JqCalendar.DayOfYear(year, month, day),
        };
    }

    /// <summary>Sets every field, and the daylight saving time state, from another broken-down time.</summary>
    /// <param name="source">The fields to copy.</param>
    public void CopyFieldsFrom(JqBrokenDownTime source)
    {
        Year = source.Year;
        Month = source.Month;
        Day = source.Day;
        Hour = source.Hour;
        Minute = source.Minute;
        Second = source.Second;
        WeekDay = source.WeekDay;
        YearDay = source.YearDay;
        IsDaylightSaving = source.IsDaylightSaving;
        UtcOffset = source.UtcOffset;
        ZoneName = source.ZoneName;
        IsZoneKnown = source.IsZoneKnown;
    }

    /// <summary>
    /// Gets the seconds since 1970-01-01T00:00:00 the fields name read as UTC, normalising any field out of its
    /// range as <c>timegm</c> does (month 12 is January of the next year); the day of the week and of the year are
    /// ignored.
    /// </summary>
    /// <returns>The seconds.</returns>
    public long ToSeconds()
    {
        long years = FullYear + JqCalendar.FloorDivide(Month, 12);
        int month = (int)JqCalendar.FloorModulo(Month, 12) + 1;
        long days = JqCalendar.DaysFromCivil(years, month, Day);
        return (days * JqCalendar.SecondsPerDay) + (Hour * 3600L) + (Minute * 60L) + Second;
    }

    /// <summary>
    /// Gets jq's array for the fields (builtin.c's <c>tm2jv</c>): year as written, month, day, hours, minutes,
    /// seconds plus the fraction of <paramref name="fractionalSeconds"/>, day of the week, day of the year.
    /// </summary>
    /// <param name="fractionalSeconds">The number the fields came from, whose fraction is added to the seconds.</param>
    /// <returns>The array.</returns>
    public JqArray ToJq(double fractionalSeconds)
    {
        double fraction = fractionalSeconds - Math.Floor(fractionalSeconds);
        return new JqArray(
        [
            new JqNumber(WrittenYear), new JqNumber(Month), new JqNumber(Day), new JqNumber(Hour), new JqNumber(Minute),
            new JqNumber(Second + fraction), new JqNumber(WeekDay), new JqNumber(YearDay),
        ]);
    }

    /// <summary>
    /// builtin.c's <c>set_tm_wday</c>: sets the day of the week with Gauss's formula in C's truncating division, which
    /// is a day out for January and February of a century's first year.
    /// </summary>
    public void RecomputeWeekDay()
    {
        long century = WrittenYear / 100;
        long year = (WrittenYear % 100) - (Month < 2 ? 1 : 0);
        int month = Month - 1 < 1 ? Month - 1 + 12 : Month - 1;
        long sum = Day + (long)Math.Floor((2.6 * month) - 0.2) + year + (long)Math.Floor(year / 4.0)
            + (long)Math.Floor(century / 4.0) - (2 * century);
        int weekDay = (int)(sum % 7);
        WeekDay = weekDay < 0 ? weekDay + 7 : weekDay;
    }

    /// <summary>
    /// builtin.c's <c>set_tm_yday</c>, which jq calls on macOS: sets the day of the year from the month and the day of
    /// the month, -1 for the 0th of January when neither was read.
    /// </summary>
    public void RecomputeYearDay() => YearDay = JqCalendar.DayOfYear(FullYear, Month + 1, Day);
}
