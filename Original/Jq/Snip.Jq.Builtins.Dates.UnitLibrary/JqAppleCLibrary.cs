using System.Diagnostics.CodeAnalysis;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// Apple's Libc as jq-1.8.2's macOS builds run on it, measured on macOS 26 (ADR-0211). Apple's published
/// Libc-1752.120.2 (BSD licences and the public domain) explains the answers; this is written independently.
/// </summary>
/// <param name="zone">The time zone local time is in, as .NET gives it.</param>
/// <param name="isNaNZero">Whether the processor converts NaN to 0 seconds, as Apple silicon does, or to none that fit.</param>
/// <param name="localZone">The zone as Apple's Libc has it, or <see langword="null"/> to answer from <paramref name="zone"/>.</param>
/// <param name="timeLocale">The locale <c>LC_TIME</c> is in, or <see langword="null"/> for the C locale.</param>
internal sealed class JqAppleCLibrary(TimeZoneInfo zone, bool isNaNZero, JqUnixZone? localZone = null, string? timeLocale = null)
    : JqUnixCLibrary(zone, localZone, UniversalZoneName, EarliestSecondMade)
{
    /// <summary>Gets the format <c>%x</c> writes and reads in the locale.</summary>
    public string DateFormat { get; } = JqTimeLocale.AppleDateFormat(timeLocale);

    private const string UniversalZoneName = "UTC";

    /// <summary><c>tzname[0]</c> as <c>localtime</c> last left it, or <see langword="null"/> before it has converted standard time.</summary>
    private string? lastStandardName;

    /// <summary>1900-01-01T00:00:00: Apple's <c>mktime</c> and <c>timegm</c> refuse any earlier year.</summary>
    private const long EarliestSecondMade = -2_208_988_800;

    /// <inheritdoc/>
    protected override string UnmadeUniversalZoneName => UniversalZoneName;

    /// <inheritdoc/>
    public override bool TryUniversal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        return base.TryUniversal(isNaNZero && double.IsNaN(seconds) ? 0 : seconds, out time);
    }

    /// <inheritdoc/>
    /// <remarks>Only the local year has to fit <c>tm_year</c>, not the UTC one.</remarks>
    public override bool TryLocal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        double converted = isNaNZero && double.IsNaN(seconds) ? 0 : seconds;
        time = Math.Abs(converted) < long.MaxValue ? Local((long)converted) : null;
        if (time is { IsDaylightSaving: false })
        {
            lastStandardName = time.ZoneName;
        }

        return time is not null;
    }

    /// <summary>Gets the UTC fields of the seconds <c>strptime</c> read with <c>%s</c>.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The fields, or <see langword="null"/> when their year does not fit <c>tm_year</c>.</returns>
    public JqBrokenDownTime? ToUniversal(long seconds) => IsRepresentable(seconds) ? Universal(seconds) : null;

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
        return Local(CanMake(seconds) ? seconds - offsetSeconds : -1)!;
    }

    /// <inheritdoc/>
    public override long MakeUniversal(JqBrokenDownTime time)
    {
        MoveSecondsPastTheLastYear(time);
        return base.MakeUniversal(time);
    }

    /// <inheritdoc/>
    public override string? FormatUniversal(JqBrokenDownTime time, string format)
    {
        MoveSecondsPastTheLastYear(time);
        return base.FormatUniversal(time, format);
    }

    /// <inheritdoc/>
    public override string? FormatLocal(JqBrokenDownTime time, string format)
    {
        MoveSecondsPastTheLastYear(time);
        return base.FormatLocal(time, format);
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
    /// <remarks>
    /// Apple's <c>mktime</c> leaves such fields marked as standard time, and <c>%Z</c> then writes <c>tzname[0]</c>, which
    /// <c>localtime</c> has set to the name of the standard time it last converted: before a zone's first change, such as
    /// <c>LMT</c> and not the zone's present name, as measured on macOS.
    /// </remarks>
    protected override void SetZoneOfUnmadeLocalTime(JqBrokenDownTime time) => time.ZoneName = lastStandardName ?? LocalZone.StandardName;

    /// <inheritdoc/>
    /// <remarks>jq sets <c>TZ</c> to UTC around its <c>strftime</c>, so <c>%s</c> and <c>%z</c> read UTC fields as UTC.</remarks>
    protected override string? Format(JqBrokenDownTime time, string format, bool universal)
    {
        TimeSpan standardOffset = universal ? TimeSpan.Zero : TimeSpan.FromSeconds(LocalZone.StandardOffsetSeconds);
        return JqAppleStrftime.Format(time, format, standardOffset, () => universal ? MakeUniversal(time) : MakeLocal(time, null) ?? -1, DateFormat);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Apple's <c>mktime</c> searches every second by halving for one whose local time is the wall clock's. So which of
    /// two instants it gives when clocks go back is where the halving lands. Seconds outside 0 to 59 are added to the
    /// instant found for the rest of the fields, or, when clocks skip that, carried into the minutes first. A time
    /// daylight saving time skips is then taken as standard time, which makes it an hour later on the clock.
    /// </remarks>
    protected override long? MakeLocal(JqBrokenDownTime time, bool? daylightSaving)
    {
        long wallSeconds = time.ToSeconds();
        return CanMake(wallSeconds) ? SecondsOfWallClock(wallSeconds, time.Second) : null;
    }

    private long? SecondsOfWallClock(long wallSeconds, int second)
    {
        int secondsToAdd = second is >= 0 and <= 59 ? 0 : second;
        return (SearchWallClock(wallSeconds - secondsToAdd) + secondsToAdd)
            ?? SearchWallClock(wallSeconds)
            ?? SecondsOfSkippedTime(wallSeconds);
    }

    /// <summary>
    /// Changes fields whose seconds past 59 carry them out of the last year <c>tm_year</c> holds: Apple's <c>timegm</c>
    /// and <c>mktime</c> write the time of day they carry to, fail on the year, and then try again with the date as it was.
    /// </summary>
    private static void MoveSecondsPastTheLastYear(JqBrokenDownTime time)
    {
        ArgumentNullException.ThrowIfNull(time);
        long seconds = time.ToSeconds();
        if (time.Second > 59 && seconds > LatestSecond && seconds - time.Second <= LatestSecond)
        {
            JqBrokenDownTime carried = JqBrokenDownTime.FromSeconds(JqCalendar.FloorModulo(seconds, JqCalendar.SecondsPerDay));
            (time.Hour, time.Minute, time.Second) = (carried.Hour, carried.Minute, carried.Second);
        }
    }

    private long? SecondsOfSkippedTime(long wallSeconds)
    {
        long seconds = wallSeconds - OffsetAt(wallSeconds - JqCalendar.SecondsPerDay).Seconds;
        return OffsetAt(seconds).IsDaylightSaving ? seconds : null;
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
        const long LongestOffset = 2 * JqCalendar.SecondsPerDay;
        long nearby = Math.Clamp(seconds, EarliestSecond - LongestOffset, LatestSecond + LongestOffset);
        return (nearby + OffsetAt(nearby).Seconds).CompareTo(wallSeconds);
    }
}
