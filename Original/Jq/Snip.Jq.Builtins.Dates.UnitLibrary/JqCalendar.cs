namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The proleptic Gregorian calendar over whole days since 1970-01-01, for any year a <see cref="long"/> holds: the
/// arithmetic the C library's <c>gmtime</c> and <c>timegm</c> do, written from the calendar's rules.
/// </summary>
internal static class JqCalendar
{
    /// <summary>The seconds in a day.</summary>
    public const long SecondsPerDay = 86_400;

    private const long DaysPerEra = 146_097;

    private static readonly int[] DaysBeforeMonth = [0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334];

    /// <summary>Gets whether a year has a 29th of February.</summary>
    /// <param name="year">The year, as written (2015, not 115).</param>
    /// <returns>Whether the year is a leap year.</returns>
    public static bool IsLeapYear(long year) => (year % 4 == 0 && year % 100 != 0) || year % 400 == 0;

    /// <summary>Gets the number of days in a year.</summary>
    /// <param name="year">The year, as written.</param>
    /// <returns>365 or 366.</returns>
    public static int DaysInYear(long year) => IsLeapYear(year) ? 366 : 365;

    /// <summary>Gets the days from 1970-01-01 to a date, negative before it.</summary>
    /// <param name="year">The year, as written.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="day">The day of the month; any value, counted on from the first of the month.</param>
    /// <returns>The day number.</returns>
    public static long DaysFromCivil(long year, int month, long day)
    {
        long shiftedYear = month <= 2 ? year - 1 : year;
        long era = FloorDivide(shiftedYear, 400);
        long yearOfEra = shiftedYear - (era * 400);
        long dayOfYear = (((153 * (month > 2 ? month - 3 : month + 9)) + 2) / 5) + day - 1;
        long dayOfEra = (yearOfEra * 365) + (yearOfEra / 4) - (yearOfEra / 100) + dayOfYear;
        return (era * DaysPerEra) + dayOfEra - 719_468;
    }

    /// <summary>Gets the date a day number falls on.</summary>
    /// <param name="days">The days from 1970-01-01.</param>
    /// <returns>The year as written, the month 1 to 12 and the day of the month.</returns>
    public static (long Year, int Month, int Day) CivilFromDays(long days)
    {
        long shifted = days + 719_468;
        long era = FloorDivide(shifted, DaysPerEra);
        long dayOfEra = shifted - (era * DaysPerEra);
        long yearOfEra = (dayOfEra - (dayOfEra / 1460) + (dayOfEra / 36_524) - (dayOfEra / 146_096)) / 365;
        long dayOfYear = dayOfEra - ((365 * yearOfEra) + (yearOfEra / 4) - (yearOfEra / 100));
        long monthIndex = ((5 * dayOfYear) + 2) / 153;
        int day = (int)(dayOfYear - (((153 * monthIndex) + 2) / 5) + 1);
        int month = (int)(monthIndex < 10 ? monthIndex + 3 : monthIndex - 9);
        long year = yearOfEra + (era * 400) + (month <= 2 ? 1 : 0);
        return (year, month, day);
    }

    /// <summary>Gets the day of the year, 0 for the 1st of January.</summary>
    /// <param name="year">The year, as written.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="day">The day of the month.</param>
    /// <returns>The day of the year.</returns>
    public static int DayOfYear(long year, int month, int day)
    {
        int leapDay = month > 2 && IsLeapYear(year) ? 1 : 0;
        return DaysBeforeMonth[month - 1] + leapDay + day - 1;
    }

    /// <summary>Gets the day of the week of a day number, 0 for Sunday.</summary>
    /// <param name="days">The days from 1970-01-01, a Thursday.</param>
    /// <returns>The day of the week.</returns>
    public static int DayOfWeek(long days) => (int)FloorModulo(days + 4, 7);

    /// <summary>Divides rounding toward negative infinity.</summary>
    /// <param name="dividend">The dividend.</param>
    /// <param name="divisor">The divisor, positive.</param>
    /// <returns>The floored quotient.</returns>
    public static long FloorDivide(long dividend, long divisor)
    {
        long quotient = dividend / divisor;
        return dividend % divisor < 0 ? quotient - 1 : quotient;
    }

    /// <summary>Gets the remainder of <see cref="FloorDivide"/>, never negative.</summary>
    /// <param name="dividend">The dividend.</param>
    /// <param name="divisor">The divisor, positive.</param>
    /// <returns>The remainder, 0 to <paramref name="divisor"/> less one.</returns>
    public static long FloorModulo(long dividend, long divisor) => dividend - (FloorDivide(dividend, divisor) * divisor);
}
