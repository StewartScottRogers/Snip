using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// The time zones mlr 6.24.0 finds by name with no database named to it (ADR-0267): on Windows only <c>UTC</c>, elsewhere the
/// IANA names (<c>Asia/Tokyo</c>) of the operating system's database, on Linux in their exact spelling.
/// </summary>
/// <param name="platform">Go's name of the platform, such as <c>linux/amd64</c>.</param>
internal sealed class MillerSystemTimeZones(string platform) : IMillerTimeZoneLookup
{
    private readonly bool hasDatabase = !platform.StartsWith("windows/", StringComparison.Ordinal);

    private readonly StringComparison spelling =
        platform.StartsWith("linux/", StringComparison.Ordinal) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <inheritdoc/>
    public TimeZoneInfo? FindTimeZone(string name)
    {
        if (name == "UTC")
        {
            return TimeZoneInfo.Utc;
        }

        return this.hasDatabase && TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? zone) && this.IsDatabaseName(zone, name) ? zone : null;
    }

    /// <summary>.NET also takes Windows names (<c>Tokyo Standard Time</c>) and, for a zone it has read before, any letter case, which Go's file lookup does not.</summary>
    private bool IsDatabaseName(TimeZoneInfo zone, string name) => zone.HasIanaId && string.Equals(zone.Id, name, this.spelling);
}
