namespace Snip.Eza.Metadata.UnitTests;

/// <summary>A clock stopped at one instant, in a fixed-offset local time zone.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now, TimeSpan zoneOffset) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("Fixed", zoneOffset, "Fixed", "Fixed");

    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}
