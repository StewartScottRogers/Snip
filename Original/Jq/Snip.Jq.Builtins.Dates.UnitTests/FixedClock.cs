namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// A clock stopped at one instant in one time zone, standing in for the system clock and zone the pinned jq read.
/// </summary>
internal sealed class FixedClock(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
{
    /// <summary>Gets Arizona's zone as Windows names it, with no daylight saving time: the zone jq was measured in.</summary>
    public static TimeZoneInfo Arizona { get; } = TimeZoneInfo.CreateCustomTimeZone(
        "US Mountain Standard Time", TimeSpan.FromHours(-7), "US Mountain Standard Time", "US Mountain Standard Time");

    /// <summary>Gets the zone the C runtime builds from <c>TZ=IST-5:30</c>: UTC+5:30 as IST.</summary>
    public static TimeZoneInfo India { get; } = TimeZoneInfo.CreateCustomTimeZone(
        "IST-5:30", new TimeSpan(5, 30, 0), "IST-5:30", "IST");

    /// <summary>
    /// Gets the zone the C runtime builds from <c>TZ=EST5EDT</c>: UTC-5 as EST, UTC-4 as EDT from the second Sunday of
    /// March to the first Sunday of November at 02:00, the rule jq was measured under with that variable set.
    /// </summary>
    public static TimeZoneInfo Eastern { get; } = TimeZoneInfo.CreateCustomTimeZone(
        "EST5EDT",
        TimeSpan.FromHours(-5),
        "EST5EDT",
        "EST",
        "EDT",
        [
            TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
                DateTime.MinValue.Date,
                DateTime.MaxValue.Date,
                TimeSpan.FromHours(1),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 2, DayOfWeek.Sunday),
                TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1, DayOfWeek.Sunday)),
        ]);

    /// <inheritdoc/>
    public override TimeZoneInfo LocalTimeZone => zone;

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow() => now;
}
