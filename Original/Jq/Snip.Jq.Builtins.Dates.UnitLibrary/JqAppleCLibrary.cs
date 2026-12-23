namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Apple's Libc as jq-1.8.2's macOS build runs on it. No Mac was measured: the behaviour is read from jq's own
/// <c>__APPLE__</c> branches and from Apple's published Libc-1752.120.2 (BSD licences and the public domain), and written
/// here independently (ADR-0211).
/// </summary>
/// <param name="zone">The time zone local time is in.</param>
internal sealed class JqAppleCLibrary(TimeZoneInfo zone) : JqUnixCLibrary(zone, UniversalZoneName, EarliestSecondMade)
{
    private const string UniversalZoneName = "UTC";

    /// <summary>1900-01-01T00:00:00: Apple's <c>mktime</c> and <c>timegm</c> refuse any earlier year.</summary>
    private const long EarliestSecondMade = -2_208_988_800;

    /// <inheritdoc/>
    protected override string UnmadeUniversalZoneName => UniversalZoneName;

    /// <summary>
    /// Gets the instant the text <c>strptime</c> read with <c>%z</c>, <c>%s</c> or <c>%Z</c> as GMT names, in local
    /// time: Apple's <c>strptime</c> converts those fields through <c>timegm</c> and <c>localtime</c>, a time it cannot
    /// make becoming one second before the epoch.
    /// </summary>
    /// <param name="time">The fields read.</param>
    /// <param name="offsetSeconds">The offset from UTC they are in.</param>
    /// <returns>The local fields.</returns>
    public JqBrokenDownTime ToLocal(JqBrokenDownTime time, long offsetSeconds)
    {
        ArgumentNullException.ThrowIfNull(time);
        long seconds = time.ToSeconds();
        TryLocal(CanMake(seconds) ? seconds - offsetSeconds : -1, out JqBrokenDownTime? local);
        return local!;
    }

    /// <inheritdoc/>
    public override (JqBrokenDownTime Time, string Remainder)? Parse(string text, string format)
    {
        if (JqAppleStrptime.Parse(text, format, this) is not { } parsed)
        {
            return null;
        }

        parsed.Time.RecomputeWeekDay();
        parsed.Time.RecomputeYearDay();
        return parsed;
    }

    /// <inheritdoc/>
    /// <remarks>jq sets <c>TZ</c> to UTC around its <c>strftime</c>, so <c>%s</c> and <c>%z</c> read UTC fields as UTC.</remarks>
    protected override string? Format(JqBrokenDownTime time, string format, bool universal)
    {
        TimeSpan standardOffset = universal ? TimeSpan.Zero : Zone.BaseUtcOffset;
        return JqAppleStrftime.Format(time, format, standardOffset, () => universal ? MakeUniversal(time) : MakeLocal(time, null) ?? -1);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Apple's <c>mktime</c> searches every second by halving for one whose local time is the wall clock's. So which of
    /// two instants it gives when clocks go back is where the halving lands, and a time clocks skip going forward has
    /// none and fails. Seconds outside 0 to 59 are added to the instant found.
    /// </remarks>
    protected override long? MakeLocal(JqBrokenDownTime time, bool? daylightSaving)
    {
        long wallSeconds = time.ToSeconds();
        int secondsToAdd = time.Second is >= 0 and <= 59 ? 0 : time.Second;
        return CanMake(wallSeconds) ? SearchWallClock(wallSeconds - secondsToAdd) + secondsToAdd : null;
    }

    private long? SearchWallClock(long wallSeconds)
    {
        long lowest = long.MinValue;
        long highest = long.MaxValue;
        while (true)
        {
            long middle = Math.Clamp((lowest / 2) + (highest / 2), lowest, highest);
            int order = CompareLocalTime(middle, wallSeconds);
            if (order == 0)
            {
                return middle;
            }

            if (middle == lowest)
            {
                middle++;
                lowest++;
            }
            else if (middle == highest)
            {
                middle--;
                highest--;
            }

            if (lowest > highest)
            {
                return null;
            }

            if (order > 0)
            {
                highest = middle;
            }
            else
            {
                lowest = middle;
            }
        }
    }

    private int CompareLocalTime(long seconds, long wallSeconds)
    {
        return IsRepresentable(seconds) ? (seconds + OffsetAt(seconds).Seconds).CompareTo(wallSeconds) : Math.Sign(seconds);
    }
}
