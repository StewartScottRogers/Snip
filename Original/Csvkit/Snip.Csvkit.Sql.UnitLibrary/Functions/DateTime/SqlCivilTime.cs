namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// A date and time as its written parts. They may name a day past the month's end (<c>2023-02-31</c>) or hour 24, which
/// SQLite accepts and keeps until something shifts the value (observed, sqlite3 3.50.4).
/// </summary>
/// <param name="Year">The year, negative before year 0.</param>
/// <param name="Month">1 to 12.</param>
/// <param name="Day">1 to 31, whatever the month.</param>
/// <param name="Hour">0 to 24.</param>
/// <param name="Minute">0 to 59.</param>
/// <param name="Second">0 up to 60, with its fraction.</param>
internal readonly record struct SqlCivilTime(int Year, int Month, int Day, int Hour, int Minute, double Second)
{
    /// <summary>The days <see cref="Day"/> lies past the month's end; 0 for a real date.</summary>
    internal int DaysPastMonthEnd => Math.Max(0, Day - SqlJulianDay.DaysInMonth(Year, Month));

    /// <summary>The time of day in milliseconds, the seconds rounded to the nearest.</summary>
    internal long MillisecondOfDay =>
        (Hour * SqlJulianDay.MillisecondsPerHour) + (Minute * SqlJulianDay.MillisecondsPerMinute) + SecondMilliseconds;

    /// <summary><see cref="Second"/> in milliseconds, rounded to the nearest.</summary>
    internal long SecondMilliseconds => (long)((Second * SqlJulianDay.MillisecondsPerSecond) + 0.5);

    /// <summary>The instant on the <see cref="SqlJulianDay"/> scale.</summary>
    internal long Instant => SqlJulianDay.StartOf(Year, Month, Day) + MillisecondOfDay;

    /// <summary>The parts of an in-range instant.</summary>
    internal static SqlCivilTime Of(long instant)
    {
        (int year, int month, int day) = SqlJulianDay.DateOf(instant);
        long time = SqlJulianDay.TimeOfDay(instant);
        return new SqlCivilTime(
            year,
            month,
            day,
            (int)(time / SqlJulianDay.MillisecondsPerHour),
            (int)(time / SqlJulianDay.MillisecondsPerMinute % 60),
            time % SqlJulianDay.MillisecondsPerMinute / (double)SqlJulianDay.MillisecondsPerSecond);
    }
}
