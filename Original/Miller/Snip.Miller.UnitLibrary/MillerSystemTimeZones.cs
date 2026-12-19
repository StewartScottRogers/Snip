using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>The operating system's time zones, found by their IANA names (<c>Asia/Tokyo</c>), as Go's <c>time.LoadLocation</c> does.</summary>
internal sealed class MillerSystemTimeZones : IMillerTimeZoneLookup
{
    /// <inheritdoc/>
    public TimeZoneInfo? FindTimeZone(string name) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? zone) ? zone : null;
}
