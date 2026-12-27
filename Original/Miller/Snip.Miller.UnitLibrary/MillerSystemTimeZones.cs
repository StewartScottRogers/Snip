using Snip.Miller.Dsl.Functions;
using Snip.UserSettings;

namespace Snip.Miller;

/// <summary>
/// The time zones mlr 6.24.0 finds by name, looked for where Go looks: the database <c>ZONEINFO</c> names, then the operating
/// system's (IANA names such as <c>Asia/Tokyo</c>, on Linux in their exact spelling; none on Windows, where only <c>UTC</c> is
/// known without the other two, ADR-0267), then <c>lib/time/zoneinfo.zip</c> under <c>GOROOT</c> (ADR-0498). Neither variable
/// is obeyed while the user's settings are ignored (ADR-0440). The system database's abbreviations come from its files
/// (ADR-0492). A name that would leave a database is never looked for.
/// </summary>
/// <param name="platform">Go's name of the platform, such as <c>linux/amd64</c>.</param>
/// <param name="databaseFolder">The folder of the operating system's database.</param>
/// <param name="readZoneInfo">Reads <c>ZONEINFO</c>; it is read once, at the first zone looked for, as Go reads it.</param>
/// <param name="goRoot"><c>GOROOT</c> as the run started with it.</param>
internal sealed class MillerSystemTimeZones(
    string platform,
    string databaseFolder = "/usr/share/zoneinfo",
    Func<string?>? readZoneInfo = null,
    string? goRoot = null) : IMillerTimeZoneLookup
{
    /// <summary>The most zones and files kept, so that a program that asks for ever new spellings does not fill the memory.</summary>
    private const int LargestCacheSize = 2048;

    private readonly bool hasDatabase = !platform.StartsWith("windows/", StringComparison.Ordinal);

    private readonly StringComparison spelling =
        platform.StartsWith("linux/", StringComparison.Ordinal) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    private readonly MillerZoneFiles zoneFiles = new(platform.StartsWith("windows/", StringComparison.Ordinal));

    private readonly Lazy<string> zoneInfo = new(() => readZoneInfo?.Invoke() ?? string.Empty);

    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);

    private readonly Dictionary<string, MillerTzifZone> zones = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public TimeZoneInfo? FindTimeZone(string name)
    {
        if (name == "UTC")
        {
            return TimeZoneInfo.Utc;
        }

        return this.MayLookInTheSystemFor(name) && TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? zone) && this.IsDatabaseName(zone, name)
            ? zone
            : null;
    }

    /// <inheritdoc/>
    public Func<long, (long OffsetSeconds, string Abbreviation)>? FindDatabaseZone(string name)
    {
        if (UserSettingsGate.IsIgnoring)
        {
            return null;
        }

        return this.ZoneNamed(name) is { } zone ? zone.At : null;
    }

    private MillerTzifZone? ZoneNamed(string name)
    {
        if (!this.zones.TryGetValue(name, out MillerTzifZone? zone))
        {
            zone = this.NamedByZoneInfo(name) ?? this.UnderGoRoot(name);
            if (zone is not null && this.zones.Count < LargestCacheSize)
            {
                this.zones.Add(name, zone);
            }
        }

        return zone;
    }

    /// <inheritdoc/>
    public string? FindAbbreviation(string name, long epochSeconds, long offsetSeconds) =>
        this.MayLookInTheSystemFor(name) ? MillerTzifAbbreviations.Find(this.FileOf(name), epochSeconds, offsetSeconds) : null;

    private bool MayLookInTheSystemFor(string name) => this.hasDatabase && this.zoneFiles.IsZoneName(name);

    private MillerTzifZone? NamedByZoneInfo(string name) =>
        this.zoneInfo.Value.Length == 0 ? null : this.ZoneIn(this.zoneInfo.Value, name);

    /// <summary>Go looks under <c>GOROOT</c> only for a name the system's database does not have.</summary>
    private MillerTzifZone? UnderGoRoot(string name) =>
        string.IsNullOrEmpty(goRoot) || this.FindTimeZone(name) is not null
            ? null
            : this.ZoneIn(goRoot.TrimEnd('/', '\\') + "/lib/time/zoneinfo.zip", name);

    private MillerTzifZone? ZoneIn(string database, string name) =>
        this.zoneFiles.Read(database, name) is { } file ? MillerTzifZone.Parse(file) : null;

    /// <summary>The bytes of the zone's file in the system's database, read once a run; none when it cannot be read.</summary>
    private byte[] FileOf(string name)
    {
        if (!this.files.TryGetValue(name, out byte[]? bytes))
        {
            bytes = this.zoneFiles.Read(databaseFolder, name) ?? [];
            if (this.files.Count < LargestCacheSize)
            {
                this.files.Add(name, bytes);
            }
        }

        return bytes;
    }

    /// <summary>.NET also takes Windows names (<c>Tokyo Standard Time</c>) and, for a zone it has read before, any letter case, which Go's file lookup does not.</summary>
    private bool IsDatabaseName(TimeZoneInfo zone, string name) => zone.HasIanaId && string.Equals(zone.Id, name, this.spelling);
}
