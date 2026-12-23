namespace Snip.Jq.Builtins.Dates;

/// <summary>The system's time zone, which the Windows C runtime uses while <c>TZ</c> is unset or empty.</summary>
/// <param name="zone">The system's time zone.</param>
internal sealed class JqWindowsSystemZone(TimeZoneInfo zone) : JqWindowsZone
{
    /// <inheritdoc/>
    public override string StandardName => zone.StandardName;

    /// <inheritdoc/>
    public override string DaylightName => zone.DaylightName;

    /// <inheritdoc/>
    public override TimeSpan StandardOffset => zone.BaseUtcOffset;

    /// <inheritdoc/>
    /// <remarks>By the rule in force without an end; the standard offset when there is none, as measured in Arizona.</remarks>
    public override TimeSpan DaylightOffset => zone.BaseUtcOffset
        + (zone.GetAdjustmentRules().LastOrDefault(rule => rule.DateEnd == DateTime.MaxValue.Date)?.DaylightDelta ?? TimeSpan.Zero);

    /// <inheritdoc/>
    public override (TimeSpan Offset, bool IsDaylightSaving) At(long universalSeconds)
    {
        DateTime instant = DateTime.UnixEpoch.AddSeconds(universalSeconds);
        return (zone.GetUtcOffset(instant), zone.IsDaylightSavingTime(instant));
    }

    /// <inheritdoc/>
    public override long UniversalSecondsOfWallClock(long wallSeconds)
    {
        if (wallSeconds is < -JqCalendar.SecondsPerDay or > JqWindowsCLibrary.LatestLocalSecond + JqCalendar.SecondsPerDay)
        {
            return -1;
        }

        DateTime wallClock = DateTime.SpecifyKind(DateTime.UnixEpoch.AddSeconds(wallSeconds), DateTimeKind.Unspecified);
        return wallSeconds - (long)zone.GetUtcOffset(wallClock).TotalSeconds;
    }
}
