namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// A zone as <see cref="TimeZoneInfo"/> describes it: offsets in whole minutes and one pair of names for all of history.
/// Used where no zone file and no <c>TZ</c> string is read.
/// </summary>
/// <param name="zone">The zone.</param>
internal sealed class JqDotNetZone(TimeZoneInfo zone) : JqUnixZone
{
    /// <summary>The seconds in 400 years, after which the calendar and so a zone's yearly rules repeat.</summary>
    private const long SecondsPerCalendarCycle = 146_097 * JqCalendar.SecondsPerDay;

    /// <summary>9999-12-31T23:59:59Z, the last second a <see cref="DateTime"/> and so a <see cref="TimeZoneInfo"/> reaches.</summary>
    private const long LatestZoneSecond = 253_402_300_799;

    /// <summary>0001-01-01T00:00:00Z, the first second a <see cref="DateTime"/> reaches.</summary>
    private const long EarliestZoneSecond = -62_135_596_800;

    /// <summary>
    /// Gets the zone's name outside daylight saving time. .NET names UTC in words where the C libraries write
    /// <c>UTC</c>; every other zone has its abbreviation while globalization is invariant, as it is in snip's hosts.
    /// </summary>
    public override string StandardName => zone.StandardName == TimeZoneInfo.Utc.StandardName ? "UTC" : zone.StandardName;

    /// <inheritdoc/>
    public override string DaylightName => zone.DaylightName;

    /// <inheritdoc/>
    public override long StandardOffsetSeconds => (long)zone.BaseUtcOffset.TotalSeconds;

    /// <inheritdoc/>
    /// <remarks>Past the year 9999 it is the answer at the same point of the calendar's 400-year cycle, and before the year 1 the zone's earliest.</remarks>
    public override JqZoneMoment At(long seconds)
    {
        long cyclesPast = seconds > LatestZoneSecond ? ((seconds - LatestZoneSecond - 1) / SecondsPerCalendarCycle) + 1 : 0;
        long withinZone = Math.Max(seconds - (cyclesPast * SecondsPerCalendarCycle), EarliestZoneSecond);
        DateTime instant = DateTime.UnixEpoch.AddSeconds(withinZone);
        bool isDaylightSaving = zone.IsDaylightSavingTime(instant);
        return new JqZoneMoment((long)zone.GetUtcOffset(instant).TotalSeconds, isDaylightSaving, isDaylightSaving ? DaylightName : StandardName);
    }
}
