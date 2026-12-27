namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// glibc as jq-1.8.2's Linux build links it, written from measuring that binary (ADR-0211), not from glibc's
/// source, which is under the LGPL.
/// </summary>
/// <param name="zone">The time zone local time is in, as .NET gives it.</param>
/// <param name="localZone">The same as glibc has it, or <see langword="null"/> to answer from <paramref name="zone"/>.</param>
internal sealed class JqGlibcCLibrary(TimeZoneInfo zone, JqUnixZone? localZone = null) : JqUnixCLibrary(zone, localZone, "GMT", EarliestSecond)
{
    /// <summary>The day of the year jq sets before <c>strptime</c>, to see whether it set one.</summary>
    private const int UnsetYearDay = 367;

    private const int WeeksSearchedForDaylightSaving = 17 * 366 / 7;

    /// <summary>The offsets tried for a wall clock's time before giving up, so that no zone file can keep the search going.</summary>
    private const int MostOffsetsTried = 8;

    /// <summary>
    /// The offset the last <c>mktime</c> found, where the next starts: of the two instants a local time names when
    /// clocks go back, <c>mktime</c> gives the one its last offset leads to.
    /// </summary>
    private long lastOffset;

    /// <inheritdoc/>
    protected override string UnmadeUniversalZoneName => LocalZone.StandardName;

    /// <inheritdoc/>
    /// <remarks>
    /// jq takes a day of the year of 367 as one <c>strptime</c> did not set and recomputes it. glibc sets the day itself
    /// whenever it reads a day of the month, so that happens only when a week 53 leads to 367. It always sets the day of
    /// the week then, so jq's recomputing of that never runs.
    /// </remarks>
    public override (JqBrokenDownTime Time, string Remainder)? Parse(string text, string format)
    {
        (JqBrokenDownTime Time, string Remainder)? parsed = JqGlibcStrptime.Parse(text, format, this);
        if (parsed is { Time: { YearDay: UnsetYearDay, Day: not 0 } time })
        {
            time.RecomputeYearDay();
        }

        return parsed;
    }

    /// <inheritdoc/>
    protected override string? Format(JqBrokenDownTime time, string format, bool universal)
    {
        return JqGlibcStrftime.Format(time, format, () => MakeLocal(time, time.IsZoneKnown ? time.IsDaylightSaving : null) ?? -1);
    }

    /// <inheritdoc/>
    protected override long? MakeLocal(JqBrokenDownTime time, bool? daylightSaving)
    {
        long namedSeconds = time.ToSeconds();
        if (!CanMake(namedSeconds))
        {
            return null;
        }

        // Seconds outside 0 to 59 are added to the instant found for the rest of the fields.
        int secondsToAdd = time.Second - Math.Clamp(time.Second, 0, 59);
        long wallSeconds = namedSeconds - secondsToAdd;
        long seconds = SecondsOfWallClock(wallSeconds);
        if (daylightSaving is { } wanted && OffsetAt(seconds).IsDaylightSaving != wanted)
        {
            seconds = wallSeconds - NearestOffset(seconds, wanted);
        }

        lastOffset = wallSeconds - seconds;
        return IsRepresentable(seconds) ? seconds + secondsToAdd : null;
    }

    /// <summary>
    /// Gets an instant whose local time is the wall clock's, starting from the last offset found, or, for a time
    /// clocks skip going forward, the later of the two instants either side's offset gives.
    /// </summary>
    private long SecondsOfWallClock(long wallSeconds)
    {
        long? previous = null;
        long current = wallSeconds - lastOffset;
        long next = wallSeconds - OffsetAt(current).Seconds;
        for (int tried = 0; next != current && tried < MostOffsetsTried; tried++)
        {
            if (next == previous)
            {
                return Math.Max(current, next);
            }

            previous = current;
            current = next;
            next = wallSeconds - OffsetAt(current).Seconds;
        }

        return current;
    }

    /// <summary>Gets the offset of the nearest time that is or is not daylight saving time, or the zone's own when it has none.</summary>
    private long NearestOffset(long seconds, bool daylightSaving)
    {
        const long SecondsPerWeek = 7 * JqCalendar.SecondsPerDay;
        return Enumerable.Range(1, WeeksSearchedForDaylightSaving)
            .SelectMany(weeks => (long[])[seconds - (weeks * SecondsPerWeek), seconds + (weeks * SecondsPerWeek)])
            .Select(OffsetAt)
            .Where(offset => offset.IsDaylightSaving == daylightSaving)
            .Select(offset => offset.Seconds)
            .FirstOrDefault(LocalZone.StandardOffsetSeconds);
    }
}
