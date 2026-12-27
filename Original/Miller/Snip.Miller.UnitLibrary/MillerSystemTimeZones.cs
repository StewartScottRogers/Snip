using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// The time zones mlr 6.24.0 finds by name with no database named to it (ADR-0267): on Windows only <c>UTC</c>, elsewhere the
/// IANA names (<c>Asia/Tokyo</c>) of the operating system's database, on Linux in their exact spelling. Their abbreviations
/// come from the database's files (ADR-0492). A name that would leave the database is never looked for.
/// </summary>
/// <param name="platform">Go's name of the platform, such as <c>linux/amd64</c>.</param>
/// <param name="databaseFolder">The folder of the operating system's database.</param>
internal sealed class MillerSystemTimeZones(string platform, string databaseFolder = "/usr/share/zoneinfo") : IMillerTimeZoneLookup
{
    private readonly bool hasDatabase = !platform.StartsWith("windows/", StringComparison.Ordinal);

    private readonly StringComparison spelling =
        platform.StartsWith("linux/", StringComparison.Ordinal) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public TimeZoneInfo? FindTimeZone(string name)
    {
        if (name == "UTC")
        {
            return TimeZoneInfo.Utc;
        }

        return this.MayLookFor(name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? zone) && this.IsDatabaseName(zone, name)
            ? zone
            : null;
    }

    /// <inheritdoc/>
    public string? FindAbbreviation(string name, long epochSeconds, long offsetSeconds) =>
        this.MayLookFor(name) ? MillerTzifAbbreviations.Find(this.FileOf(name), epochSeconds, offsetSeconds) : null;

    /// <summary>
    /// Go's <c>time.LoadLocation</c> refuses a name that starts with a separator or holds <c>..</c>. Such a name, or a rooted one,
    /// could lead the read of a zone's file outside the database.
    /// </summary>
    private bool MayLookFor(string name) =>
        this.hasDatabase
        && !name.StartsWith('/')
        && !name.StartsWith('\\')
        && !name.Contains("..", StringComparison.Ordinal)
        && !name.Contains('\0', StringComparison.Ordinal)
        && !Path.IsPathRooted(name);

    /// <summary>The bytes of the zone's file, read once a run; none when it cannot be read.</summary>
    private byte[] FileOf(string name)
    {
        if (!this.files.TryGetValue(name, out byte[]? bytes))
        {
            try
            {
                bytes = File.ReadAllBytes(Path.Combine(databaseFolder, name));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                bytes = [];
            }

            this.files.Add(name, bytes);
        }

        return bytes;
    }

    /// <summary>.NET also takes Windows names (<c>Tokyo Standard Time</c>) and, for a zone it has read before, any letter case, which Go's file lookup does not.</summary>
    private bool IsDatabaseName(TimeZoneInfo zone, string name) => zone.HasIanaId && string.Equals(zone.Id, name, this.spelling);
}
