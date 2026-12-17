namespace Snip.Fd;

/// <summary>A clock stopped at one instant, in a UTC local time zone, so time filters give the same answer on every machine.</summary>
/// <param name="now">The instant it always gives.</param>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc/>
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow() => now;
}
