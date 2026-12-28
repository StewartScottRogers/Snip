namespace Snip.Jq.Builtins.Dates;

/// <summary>A zone a <c>TZ</c> string describes, such as <c>EST5EDT,M3.2.0,M11.1.0</c>: the same rules every year.</summary>
/// <param name="standard">Standard time.</param>
/// <param name="daylight">Daylight saving time, the same as <paramref name="standard"/> for a zone without it.</param>
/// <param name="start">When daylight saving time starts, on standard time's clock.</param>
/// <param name="end">When it ends, on daylight saving time's clock.</param>
/// <param name="isStandardBeforeFirstChangeOf1970">
/// Whether no time before the first change of 1970 is daylight saving time, as macOS has it, so that a southern zone's
/// January 1970 is standard time. glibc instead takes the changes of a time before 1970 to be those days after the 1st of
/// January 1970.
/// </param>
internal sealed class JqPosixZone(
    (string Name, long OffsetSeconds) standard,
    (string Name, long OffsetSeconds) daylight,
    JqZoneRule start,
    JqZoneRule end,
    bool isStandardBeforeFirstChangeOf1970 = false) : JqUnixZone
{
    private const long EpochYear = 1970;

    /// <inheritdoc/>
    public override string StandardName => standard.Name;

    /// <inheritdoc/>
    public override string DaylightName => daylight.Name;

    /// <inheritdoc/>
    public override long StandardOffsetSeconds => standard.OffsetSeconds;

    /// <summary>Gets the zone without daylight saving time of one name and offset.</summary>
    /// <param name="name">The abbreviation.</param>
    /// <param name="offsetSeconds">The offset, positive east of Greenwich.</param>
    /// <returns>The zone.</returns>
    public static JqPosixZone Fixed(string name, long offsetSeconds) => new((name, offsetSeconds), (name, offsetSeconds), default, default);

    /// <inheritdoc/>
    public override JqZoneMoment At(long seconds)
    {
        bool isDaylightSaving = IsDaylightSaving(seconds);
        (string name, long offset) = isDaylightSaving ? daylight : standard;
        return new JqZoneMoment(offset, isDaylightSaving, name);
    }

    private bool IsDaylightSaving(long seconds)
    {
        if (isStandardBeforeFirstChangeOf1970 && seconds < FirstChangeOf1970())
        {
            return false;
        }

        long year = JqCalendar.CivilFromDays(JqCalendar.FloorDivide(seconds, JqCalendar.SecondsPerDay)).Year;
        long starts = ChangeSeconds(start, year, standard.OffsetSeconds);
        long ends = ChangeSeconds(end, year, daylight.OffsetSeconds);
        return starts > ends ? seconds < ends || seconds >= starts : seconds >= starts && seconds < ends;
    }

    private long FirstChangeOf1970() =>
        Math.Min(ChangeSeconds(start, EpochYear, standard.OffsetSeconds), ChangeSeconds(end, EpochYear, daylight.OffsetSeconds));

    private static long ChangeSeconds(JqZoneRule rule, long year, long offsetBefore)
    {
        long newYear = year > EpochYear ? JqCalendar.DaysFromCivil(year, 1, 1) : 0;
        return ((newYear + rule.DayOfYear(year)) * JqCalendar.SecondsPerDay) + rule.TimeSeconds - offsetBefore;
    }
}
