namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// Python's <c>time.struct_time</c> as parsedatetime passes it about: the nine-tuple
/// <c>(yr, mth, dy, hr, mn, sec, wd, yd, isdst)</c>, with <c>wd</c> 0 for Monday.
/// </summary>
/// <param name="Year">The year, <c>tm_year</c>.</param>
/// <param name="Month">The month, 1 to 12, <c>tm_mon</c>.</param>
/// <param name="Day">The day of the month, <c>tm_mday</c>.</param>
/// <param name="Hour">The hour, <c>tm_hour</c>.</param>
/// <param name="Minute">The minute, <c>tm_min</c>.</param>
/// <param name="Second">The second, <c>tm_sec</c>.</param>
/// <param name="WeekDay">The day of the week, 0 for Monday, <c>tm_wday</c>.</param>
/// <param name="YearDay">The day of the year, 1 to 366, <c>tm_yday</c>.</param>
/// <param name="IsDst">1 in daylight saving time, 0 outside it, -1 unknown, <c>tm_isdst</c>.</param>
public readonly record struct PythonStructTime(
    int Year, int Month, int Day, int Hour, int Minute, int Second, int WeekDay, int YearDay, int IsDst)
{
    /// <summary>
    /// <c>time.localtime()</c>: the time provider's local now, with <c>tm_isdst</c> from its local
    /// time zone.
    /// </summary>
    /// <param name="timeProvider">The clock and local time zone to read.</param>
    /// <returns>The local time as a <c>struct_time</c>.</returns>
    public static PythonStructTime LocalTime(TimeProvider timeProvider)
    {
        DateTimeOffset now = timeProvider.GetLocalNow();
        int isDst = timeProvider.LocalTimeZone.IsDaylightSavingTime(now) ? 1 : 0;
        return new PythonStructTime(
            now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second,
            ((int)now.DayOfWeek + 6) % 7, now.DayOfYear, isDst);
    }
}
