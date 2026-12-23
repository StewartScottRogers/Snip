namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The C library's conversions between seconds since the epoch and broken-down time, as the Windows C runtime the
/// pinned jq-1.8.2 binary runs on does them (measured, ADR-0152): <c>gmtime</c>, <c>localtime</c>,
/// <c>_mkgmtime</c> and <c>mktime</c>, each with that runtime's range, and the local ones in an injected time zone.
/// </summary>
/// <param name="zone">The time zone local time is in, as the C runtime reads it from the system or <c>TZ</c>.</param>
internal sealed class JqWindowsCLibrary(TimeZoneInfo zone) : JqCLibrary(zone)
{
    /// <summary>The earliest second <c>gmtime</c> and <c>_mkgmtime</c> accept: 1969-12-31T12:00:00Z.</summary>
    public const long EarliestUniversalSecond = -43_200;

    /// <summary>The latest second <c>gmtime</c> and <c>_mkgmtime</c> accept: 3001-01-19T21:59:59Z.</summary>
    public const long LatestUniversalSecond = 32_536_850_399;

    /// <summary>The latest second <c>localtime</c> and <c>mktime</c> accept: 14 hours before the universal limit.</summary>
    public const long LatestLocalSecond = LatestUniversalSecond - (14 * 3600);

    /// <summary>
    /// The day of the week the runtime's <c>gmtime</c> gives the twelve hours before the epoch: Thursday, though
    /// 1969-12-31 was a Wednesday (measured).
    /// </summary>
    private const int TheRuntimesWeekDayBeforeTheEpoch = 4;

    private const int EarliestYearField = 69;

    private const int LatestYearField = 1102;

    /// <summary>
    /// Converts seconds to UTC broken-down time as jq's <c>gmtime</c> does: the number truncated toward zero.
    /// </summary>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <param name="time">The fields, when the runtime accepts the second.</param>
    /// <returns>Whether it does.</returns>
    public override bool TryUniversal(double seconds, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        time = null;
        if (!IsWithin(seconds, EarliestUniversalSecond, LatestUniversalSecond))
        {
            return false;
        }

        time = JqBrokenDownTime.FromSeconds((long)seconds);
        if (seconds <= -1)
        {
            time.WeekDay = TheRuntimesWeekDayBeforeTheEpoch;
        }

        return true;
    }

    /// <summary>
    /// Gets <c>_mkgmtime</c>'s answer for broken-down UTC fields: the seconds they name, normalising fields out of
    /// range, or -1 when the starting year is outside the runtime's years or the result outside its range.
    /// </summary>
    /// <param name="time">The fields.</param>
    /// <returns>The seconds, or -1.</returns>
    public override long MakeUniversal(JqBrokenDownTime time)
    {
        ArgumentNullException.ThrowIfNull(time);
        if (!HasRuntimeYear(time))
        {
            return -1;
        }

        long seconds = time.ToSeconds();
        return seconds is >= EarliestUniversalSecond and <= LatestUniversalSecond ? seconds : -1;
    }

    /// <summary>
    /// Converts seconds to local broken-down time as jq's <c>localtime</c> does: the number truncated toward zero.
    /// </summary>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <param name="time">The fields, when the runtime accepts the second.</param>
    /// <returns>Whether it does.</returns>
    public override bool TryLocal(double seconds, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out JqBrokenDownTime? time)
    {
        time = null;
        if (!IsWithin(seconds, 0, LatestLocalSecond))
        {
            return false;
        }

        time = Local((long)seconds);
        return true;
    }

    /// <summary>
    /// Normalises local broken-down fields in place as <c>mktime</c> does with <c>tm_isdst</c> of -1: on success every
    /// field is in range, with the day of the week and of the year and whether daylight saving time applies; on
    /// failure (a starting year outside the runtime's, or a time outside its range) the fields are left as they were.
    /// </summary>
    /// <param name="time">The fields.</param>
    /// <returns>Whether the runtime normalised them.</returns>
    private bool TryNormaliseLocal(JqBrokenDownTime time)
    {
        long universalSeconds = HasRuntimeYear(time) ? UniversalSecondsOfWallClock(time.ToSeconds()) : -1;
        if (universalSeconds is < 0 or > LatestLocalSecond)
        {
            return false;
        }

        time.CopyFieldsFrom(Local(universalSeconds));
        return true;
    }

    /// <inheritdoc/>
    public override string NumericInputsMessage(string function) => $"{function} requires numeric inputs";

    /// <inheritdoc/>
    /// <remarks>The fields go to <c>strftime</c> as they are, unnormalised.</remarks>
    public override string? FormatUniversal(JqBrokenDownTime time, string format) => JqWindowsStrftime.Format(time, format, Zone);

    /// <inheritdoc/>
    public override string? FormatLocal(JqBrokenDownTime time, string format)
    {
        ArgumentNullException.ThrowIfNull(time);
        TryNormaliseLocal(time);
        return JqWindowsStrftime.Format(time, format, Zone);
    }

    /// <inheritdoc/>
    /// <remarks>On Windows jq always recomputes the day of the week and never the day of the year.</remarks>
    public override (JqBrokenDownTime Time, string Remainder)? Parse(string text, string format)
    {
        (JqBrokenDownTime Time, string Remainder)? parsed = JqWindowsStrptime.Parse(text, format, this);
        parsed?.Time.RecomputeWeekDay();
        return parsed;
    }

    private static bool HasRuntimeYear(JqBrokenDownTime time) => time.Year is >= EarliestYearField and <= LatestYearField;

    private static bool IsWithin(double seconds, long earliest, long latest)
    {
        double truncated = Math.Truncate(seconds);
        return truncated >= earliest && truncated <= latest;
    }

    private long UniversalSecondsOfWallClock(long wallSeconds)
    {
        if (wallSeconds is < -JqCalendar.SecondsPerDay or > LatestLocalSecond + JqCalendar.SecondsPerDay)
        {
            return -1;
        }

        DateTime wallClock = DateTime.SpecifyKind(DateTime.UnixEpoch.AddSeconds(wallSeconds), DateTimeKind.Unspecified);
        return wallSeconds - (long)Zone.GetUtcOffset(wallClock).TotalSeconds;
    }

    private JqBrokenDownTime Local(long universalSeconds)
    {
        DateTime instant = DateTime.UnixEpoch.AddSeconds(universalSeconds);
        TimeSpan offset = Zone.GetUtcOffset(instant);
        JqBrokenDownTime time = JqBrokenDownTime.FromSeconds(universalSeconds + (long)offset.TotalSeconds);
        time.IsDaylightSaving = Zone.IsDaylightSavingTime(instant);
        time.UtcOffset = offset;
        return time;
    }
}
