namespace Snip.Miller.Dsl.Functions;

/// <summary>A time-zone lookup that knows only UTC, by the name <c>UTC</c>.</summary>
internal sealed class FakeTimeZoneLookup : IMillerTimeZoneLookup
{
    public TimeZoneInfo? FindTimeZone(string name) => name == "UTC" ? TimeZoneInfo.Utc : null;
}
