namespace Snip.Csvkit.Sql.Functions.DateTime;

/// <summary>
/// The <c>localtime</c> and <c>utc</c> modifiers (<c>lang_datefunc.html</c> section 3) in the time zone of a
/// <see cref="TimeProvider"/>. "For dates outside" 1970 to 2037 SQLite maps "the year into an equivalent year within this
/// range" (section 5); observed, sqlite3 3.50.4 under <c>TZ=EST5EDT</c>: that year is 2000 plus the remainder of the year
/// by 4, so 2040 changes its clocks on 2000's dates.
/// </summary>
internal static class SqlLocalTime
{
    // How often utc corrects its guess. Observed: 02:30 on the day clocks skip from 02:00 to 03:00 reads as standard time.
    private const int Corrections = 3;

    private const long MappingEnd = SqlJulianDay.UnixEpoch + ((long)int.MaxValue * SqlJulianDay.MillisecondsPerSecond);

    /// <summary>UTC to local time; a value already local is left alone.</summary>
    /// <returns>The value, or null when the time is out of the valid range, where SQLite's result is undefined.</returns>
    internal static SqlTimeValue? ToLocal(SqlTimeValue value, TimeProvider clock)
    {
        if (value.Zone == SqlTimeZoneKnowledge.Local)
        {
            return value;
        }

        return SqlJulianDay.IsInRange(value.Instant)
            ? value.MoveTo(LocalAt(value.Instant, value.Civil, clock.LocalTimeZone)) with { Zone = SqlTimeZoneKnowledge.Local }
            : null;
    }

    /// <summary>
    /// Local time to UTC; a value already UTC is left alone. The first of two instants that share a local time wins. Observed,
    /// sqlite3 3.50.4: the conversion forgets an earlier <c>subsec</c> and what <c>floor</c> would take back.
    /// </summary>
    /// <returns>The value, or null when the time is out of the valid range, where SQLite's result is undefined.</returns>
    internal static SqlTimeValue? ToUtc(SqlTimeValue value, TimeProvider clock)
    {
        if (value.Zone == SqlTimeZoneKnowledge.Utc)
        {
            return value;
        }

        long guess = value.Instant;
        for (int correction = 0; correction < Corrections; correction++)
        {
            if (!SqlJulianDay.IsInRange(guess))
            {
                return null;
            }

            guess += value.Instant - LocalAt(guess, SqlCivilTime.Of(guess), clock.LocalTimeZone).Instant;
        }

        return new SqlTimeValue(guess) { Zone = SqlTimeZoneKnowledge.Utc };
    }

    /// <summary>The local parts at an in-range instant, a year outside 1970 to 2037 read through its equivalent.</summary>
    /// <param name="instant">The instant.</param>
    /// <param name="civil">Its parts, as written if they are: 1900-02-30 is read as 2000-02-30.</param>
    /// <param name="zone">The local time zone.</param>
    private static SqlCivilTime LocalAt(long instant, SqlCivilTime civil, TimeZoneInfo zone)
    {
        if (instant is >= SqlJulianDay.UnixEpoch and <= MappingEnd)
        {
            return SqlCivilTime.Of(instant + Offset(instant, zone));
        }

        int equivalentYear = 2000 + (civil.Year % 4);
        long equivalent = (civil with { Year = equivalentYear }).Instant;
        SqlCivilTime local = SqlCivilTime.Of(equivalent + Offset(equivalent, zone));
        return local with { Year = local.Year + civil.Year - equivalentYear };
    }

    private static long Offset(long instant, TimeZoneInfo zone) =>
        (long)zone.GetUtcOffset(DateTimeOffset.FromUnixTimeMilliseconds(instant - SqlJulianDay.UnixEpoch)).TotalMilliseconds;
}
