namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// One instant in UTC on the proleptic Gregorian calendar, broken into its calendar fields, for any
/// year a 64-bit seconds count reaches (year 0, negative years and years past 9999 included, which
/// <see cref="DateTime"/> cannot hold).
/// </summary>
internal readonly struct MillerUtcTime
{
    private const long SecondsPerDay = 86_400;

    private MillerUtcTime(long epochSeconds, int nanosecond)
    {
        this.EpochSeconds = epochSeconds;
        this.Nanosecond = nanosecond;
        this.EpochDays = FloorDivide(epochSeconds, SecondsPerDay);
        long secondOfDay = epochSeconds - (this.EpochDays * SecondsPerDay);
        this.Hour = (int)(secondOfDay / 3600);
        this.Minute = (int)(secondOfDay / 60 % 60);
        this.Second = (int)(secondOfDay % 60);
        (this.Year, this.Month, this.Day) = CivilFromDays(this.EpochDays);
    }

    /// <summary>Gets the whole seconds since 1970-01-01T00:00:00Z, rounded down.</summary>
    public long EpochSeconds { get; }

    /// <summary>Gets the nanoseconds past <see cref="EpochSeconds"/>, 0 to 999,999,999.</summary>
    public int Nanosecond { get; }

    /// <summary>Gets the whole days since 1970-01-01, rounded down.</summary>
    public long EpochDays { get; }

    /// <summary>Gets the year; 0 is 1 BC.</summary>
    public long Year { get; }

    /// <summary>Gets the month, 1 to 12.</summary>
    public int Month { get; }

    /// <summary>Gets the day of the month, from 1.</summary>
    public int Day { get; }

    /// <summary>Gets the hour, 0 to 23.</summary>
    public int Hour { get; }

    /// <summary>Gets the minute, 0 to 59.</summary>
    public int Minute { get; }

    /// <summary>Gets the second, 0 to 59.</summary>
    public int Second { get; }

    /// <summary>Gets the day of the week, Sunday 0 to Saturday 6.</summary>
    public int DayOfWeek => (int)FloorModulo(this.EpochDays + 4, 7);

    /// <summary>Gets the day of the year, 1 to 366.</summary>
    public int DayOfYear => (int)(this.EpochDays - DaysFromCivil(this.Year, 1, 1)) + 1;

    /// <summary>Makes the instant <paramref name="epochSeconds"/> plus <paramref name="nanosecond"/> nanoseconds.</summary>
    /// <param name="epochSeconds">Whole seconds since the epoch.</param>
    /// <param name="nanosecond">Nanoseconds past them, 0 to 999,999,999.</param>
    /// <returns>The instant.</returns>
    public static MillerUtcTime FromEpochSeconds(long epochSeconds, int nanosecond) => new(epochSeconds, nanosecond);

    /// <summary>Makes the instant <paramref name="epochNanoseconds"/> nanoseconds since the epoch.</summary>
    /// <param name="epochNanoseconds">Nanoseconds since the epoch; negative is before it.</param>
    /// <returns>The instant.</returns>
    public static MillerUtcTime FromEpochNanoseconds(long epochNanoseconds) =>
        new(FloorDivide(epochNanoseconds, 1_000_000_000), (int)FloorModulo(epochNanoseconds, 1_000_000_000));

    /// <summary>
    /// Makes the instant <paramref name="epochSeconds"/> seconds since the epoch as Miller does: the
    /// whole seconds rounded down, and the nanoseconds the fraction left, truncated.
    /// </summary>
    /// <param name="epochSeconds">Seconds since the epoch.</param>
    /// <returns>The instant.</returns>
    public static MillerUtcTime FromFloatSeconds(double epochSeconds)
    {
        double whole = Math.Floor(epochSeconds);
        return new((long)whole, (int)((epochSeconds - whole) * 1e9));
    }

    /// <summary>Counts the days from 1970-01-01 to the date, which may lie past the month's end and roll over.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <param name="day">The day; past the month's last day it rolls into the next month.</param>
    /// <returns>The days since 1970-01-01, negative before it.</returns>
    public static long DaysFromCivil(long year, int month, int day)
    {
        long shiftedYear = month <= 2 ? year - 1 : year;
        long era = FloorDivide(shiftedYear, 400);
        long yearOfEra = shiftedYear - (era * 400);
        long dayOfYear = ((153 * (month > 2 ? month - 3 : month + 9)) + 2) / 5 + day - 1;
        long dayOfEra = (yearOfEra * 365) + (yearOfEra / 4) - (yearOfEra / 100) + dayOfYear;
        return (era * 146_097) + dayOfEra - 719_468;
    }

    /// <summary>Gives the date <paramref name="epochDays"/> days from 1970-01-01.</summary>
    /// <param name="epochDays">Days since 1970-01-01.</param>
    /// <returns>The year, month and day.</returns>
    public static (long Year, int Month, int Day) CivilFromDays(long epochDays)
    {
        long shifted = epochDays + 719_468;
        long era = FloorDivide(shifted, 146_097);
        long dayOfEra = shifted - (era * 146_097);
        long yearOfEra = (dayOfEra - (dayOfEra / 1460) + (dayOfEra / 36_524) - (dayOfEra / 146_096)) / 365;
        long dayOfYear = dayOfEra - ((365 * yearOfEra) + (yearOfEra / 4) - (yearOfEra / 100));
        long monthIndex = ((5 * dayOfYear) + 2) / 153;
        int day = (int)(dayOfYear - (((153 * monthIndex) + 2) / 5) + 1);
        int month = (int)(monthIndex < 10 ? monthIndex + 3 : monthIndex - 9);
        long year = (yearOfEra + (era * 400)) + (month <= 2 ? 1 : 0);
        return (year, month, day);
    }

    /// <summary>Tells whether <paramref name="year"/> is a Gregorian leap year.</summary>
    /// <param name="year">The year.</param>
    /// <returns><see langword="true"/> for a leap year.</returns>
    public static bool IsLeapYear(long year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);

    /// <summary>Gives the number of days in the month.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    /// <returns>28 to 31.</returns>
    public static int DaysInMonth(long year, int month) =>
        month == 2 ? (IsLeapYear(year) ? 29 : 28) : 30 + ((month + (month / 8)) % 2);

    /// <summary>Divides, rounding toward negative infinity.</summary>
    /// <param name="dividend">The dividend.</param>
    /// <param name="divisor">The divisor, positive.</param>
    /// <returns>The quotient.</returns>
    public static long FloorDivide(long dividend, long divisor)
    {
        long quotient = dividend / divisor;
        return dividend % divisor < 0 ? quotient - 1 : quotient;
    }

    private static long FloorModulo(long dividend, long divisor) => dividend - (FloorDivide(dividend, divisor) * divisor);
}
