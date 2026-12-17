namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// A zone database of custom zones built in memory, so tests do not depend on the platform's: each
/// has the offset and abbreviation the real zone has at the instants the tests use, and
/// <c>America/New_York</c> has the United States daylight-saving rule from 2007.
/// </summary>
internal sealed class FixedTimeZoneLookup : IMillerTimeZoneLookup
{
    /// <summary>Gets America/Phoenix: UTC-7, MST, no daylight saving.</summary>
    public static TimeZoneInfo Phoenix { get; } = Fixed("America/Phoenix", -7, 0, "MST");

    private static readonly TimeZoneInfo[] Zones =
    [
        Phoenix,
        Fixed("Asia/Tokyo", 9, 0, "JST"),
        Fixed("Asia/Istanbul", 3, 0, "+03"),
        Fixed("America/Sao_Paulo", -3, 0, "-03"),
        Fixed("Asia/Kolkata", 5, 30, "India Standard Time"),
        Fixed("Asia/Kathmandu", 5, 45, "+0545"),
        Fixed("Africa/Abidjan", 0, 0, "Greenwich Mean Time"),
        Fixed("Etc/GMT+5", -5, 0, "Etc/GMT+5"),
        NewYork(),
    ];

    /// <inheritdoc/>
    public TimeZoneInfo? FindTimeZone(string name) => Array.Find(Zones, zone => zone.Id == name);

    private static TimeZoneInfo Fixed(string id, int hours, int minutes, string standardName) =>
        TimeZoneInfo.CreateCustomTimeZone(id, new TimeSpan(hours, Math.Sign(hours) * minutes, 0), id, standardName);

    private static TimeZoneInfo NewYork()
    {
        DateTime twoInTheMorning = new(1, 1, 1, 2, 0, 0);
        TimeZoneInfo.AdjustmentRule rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2007, 1, 1),
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(twoInTheMorning, 3, 2, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(twoInTheMorning, 11, 1, DayOfWeek.Sunday));
        return TimeZoneInfo.CreateCustomTimeZone("America/New_York", TimeSpan.FromHours(-5), "America/New_York", "EST", "EDT", [rule]);
    }
}
