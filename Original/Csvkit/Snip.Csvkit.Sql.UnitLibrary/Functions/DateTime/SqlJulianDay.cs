namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// Milliseconds on the Julian day scale, the instant every date and time function works on: 0 is noon UTC on
/// -4713-11-24 (<c>lang_datefunc.html</c> section 1), a day is exactly 86400 seconds and every date is Gregorian, however
/// early (section 5). Dates turn into Julian day numbers, and back, by the standard integer formulas; .NET's calendars
/// start at year 1.
/// </summary>
internal static class SqlJulianDay
{
    /// <summary>The milliseconds in a second.</summary>
    internal const long MillisecondsPerSecond = 1000;

    /// <summary>The milliseconds in a minute.</summary>
    internal const long MillisecondsPerMinute = 60 * MillisecondsPerSecond;

    /// <summary>The milliseconds in an hour.</summary>
    internal const long MillisecondsPerHour = 60 * MillisecondsPerMinute;

    /// <summary>The milliseconds in a day.</summary>
    internal const long MillisecondsPerDay = 24 * MillisecondsPerHour;

    /// <summary>1970-01-01 00:00:00, Julian day 2440587.5.</summary>
    internal const long UnixEpoch = 210_866_760_000_000;

    /// <summary>The first instant past 9999-12-31 23:59:59.999, Julian day 5373484.5.</summary>
    internal const long End = 464_269_060_800_000;

    /// <summary>The first year with a Julian day number of 0 or more.</summary>
    internal const int FirstYear = -4713;

    /// <summary>The last year the functions work for (section 5).</summary>
    internal const int LastYear = 9999;

    private const long HalfDay = MillisecondsPerDay / 2;

    private static readonly int[] DaysInCommonYearMonths = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    /// <summary>True for an instant from -4713-11-24 12:00 to the end of 9999, all SQLite can show.</summary>
    internal static bool IsInRange(long instant) => instant is >= 0 and < End;

    /// <summary>The instant a date starts; a day past the month's end runs on into the next month.</summary>
    internal static long StartOf(int year, int month, int day)
    {
        int monthsBeforeMarch = (14 - month) / 12;
        long shiftedYear = year + 4800 - monthsBeforeMarch;
        int monthFromMarch = month + (12 * monthsBeforeMarch) - 3;
        long dayNumber = day + (((153 * monthFromMarch) + 2) / 5) + (365 * shiftedYear)
            + (shiftedYear / 4) - (shiftedYear / 100) + (shiftedYear / 400) - 32045;
        return (dayNumber * MillisecondsPerDay) - HalfDay;
    }

    /// <summary>The number of the day an in-range instant falls in: the Julian day number of that day's noon.</summary>
    internal static long DayNumber(long instant) => (instant + HalfDay) / MillisecondsPerDay;

    /// <summary>The milliseconds since midnight of an in-range instant.</summary>
    internal static long TimeOfDay(long instant) => (instant + HalfDay) % MillisecondsPerDay;

    /// <summary>The day of the week an in-range instant falls on, Sunday being 0.</summary>
    internal static int DayOfWeek(long instant) => (int)((DayNumber(instant) + 1) % 7);

    /// <summary>The date an in-range instant falls on.</summary>
    internal static (int Year, int Month, int Day) DateOf(long instant)
    {
        long shifted = DayNumber(instant) + 32044;
        long centuries = ((4 * shifted) + 3) / 146097;
        long dayOfCentury = shifted - (146097 * centuries / 4);
        long years = ((4 * dayOfCentury) + 3) / 1461;
        long dayOfYear = dayOfCentury - (1461 * years / 4);
        long monthFromMarch = ((5 * dayOfYear) + 2) / 153;
        int day = (int)(dayOfYear - (((153 * monthFromMarch) + 2) / 5) + 1);
        int month = (int)(monthFromMarch + 3 - (12 * (monthFromMarch / 10)));
        return ((int)((100 * centuries) + years - 4800 + (monthFromMarch / 10)), month, day);
    }

    /// <summary>The days in a month.</summary>
    internal static int DaysInMonth(int year, int month) =>
        month == 2 && IsLeapYear(year) ? 29 : DaysInCommonYearMonths[month - 1];

    private static bool IsLeapYear(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
}
