using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// A time zone the local-time functions convert with: the offset and abbreviation at an instant, and
/// the instant a wall-clock time names, chosen as Go's <c>time.Date</c> chooses it in a gap or an overlap.
/// Instants outside the years 1 to 9999 take the zone's answer at the nearest end of that range.
/// </summary>
internal sealed class MillerTimeZone
{
    private const long EarliestSeconds = -62_135_596_800;

    private const long LatestSeconds = 253_402_300_799;

    private readonly Func<long, MillerZoneOffset> offsetAt;

    /// <summary>Makes a zone of the operating system's.</summary>
    /// <param name="zone">The zone.</param>
    /// <param name="findAbbreviation">Gives the tz database's abbreviation at an instant with an offset, or <see langword="null"/> when it cannot tell.</param>
    public MillerTimeZone(TimeZoneInfo zone, Func<long, long, string?>? findAbbreviation = null) =>
        this.offsetAt = epochSeconds => OffsetIn(zone, findAbbreviation, epochSeconds);

    /// <summary>Makes a zone of a time-zone database the run was told of.</summary>
    /// <param name="databaseZone">Gives the offset and abbreviation at an instant.</param>
    public MillerTimeZone(Func<long, (long OffsetSeconds, string Abbreviation)> databaseZone) =>
        this.offsetAt = epochSeconds =>
        {
            (long offset, string abbreviation) = databaseZone(epochSeconds);
            return new MillerZoneOffset(offset, abbreviation);
        };

    /// <summary>Gets UTC.</summary>
    public static MillerTimeZone Utc { get; } = new(TimeZoneInfo.Utc);

    /// <summary>Gives the zone's offset and abbreviation at an instant.</summary>
    /// <param name="epochSeconds">The instant, in seconds since the epoch.</param>
    /// <returns>
    /// The offset; the abbreviation is the tz database's when it is found, else the zone's own name when it is one (such as <c>JST</c> or <c>+03</c>),
    /// otherwise <c>UTC</c> for a zero offset or Go's numeric form, <c>+09</c> or <c>+0530</c>.
    /// </returns>
    public MillerZoneOffset OffsetAt(long epochSeconds) => this.offsetAt(epochSeconds);

    private static MillerZoneOffset OffsetIn(TimeZoneInfo zone, Func<long, long, string?>? findAbbreviation, long epochSeconds)
    {
        DateTime instant = DateTime.UnixEpoch.AddSeconds(Math.Clamp(epochSeconds, EarliestSeconds, LatestSeconds));
        long offset = (long)zone.GetUtcOffset(instant).TotalSeconds;
        string name = zone.IsDaylightSavingTime(instant) ? zone.DaylightName : zone.StandardName;
        string? found = findAbbreviation?.Invoke(epochSeconds, offset);
        return new MillerZoneOffset(offset, found ?? (IsAbbreviation(name) ? name : NumericAbbreviation(offset)));
    }

    /// <summary>Gives the wall-clock time the zone shows at an instant, and the offset it used.</summary>
    /// <param name="instant">The instant.</param>
    /// <returns>The wall-clock time, as a <see cref="MillerUtcTime"/> holding its fields, and the offset.</returns>
    public (MillerUtcTime WallTime, MillerZoneOffset Offset) ToWallTime(MillerUtcTime instant)
    {
        MillerZoneOffset offset = this.OffsetAt(instant.EpochSeconds);
        return (MillerUtcTime.FromEpochSeconds(unchecked(instant.EpochSeconds + offset.OffsetSeconds), instant.Nanosecond), offset);
    }

    /// <summary>
    /// Gives the instant a wall-clock time names in this zone. Like Go's <c>time.Date</c>, it takes the
    /// offset at the wall time read as UTC, then the offset at the instant that gives: a time in a gap
    /// moves past it and a time in an overlap takes the earlier offset's period as Go does. A zone
    /// abbreviation parsed with the time decides as Go's parser does: <c>UTC</c> or a name the zone does
    /// not show then means offset zero.
    /// </summary>
    /// <param name="wallSeconds">The wall-clock time as seconds since 1970-01-01T00:00:00 on that clock.</param>
    /// <param name="zoneName">The abbreviation parsed with <c>%Z</c>, or <see langword="null"/>.</param>
    /// <returns>The instant, in seconds since the epoch.</returns>
    public long WallToEpochSeconds(long wallSeconds, string? zoneName)
    {
        MillerZoneOffset offset = this.OffsetAt(unchecked(wallSeconds - this.OffsetAt(wallSeconds).OffsetSeconds));
        bool zoneNameAgrees = zoneName is null || zoneName == offset.Abbreviation;
        return zoneNameAgrees ? unchecked(wallSeconds - offset.OffsetSeconds) : wallSeconds;
    }

    private static bool IsAbbreviation(string name) =>
        name.Length is >= 2 and <= 6 && name.All(character => char.IsAsciiLetterOrDigit(character) || character is '+' or '-');

    private static string NumericAbbreviation(long offsetSeconds)
    {
        if (offsetSeconds == 0)
        {
            return "UTC";
        }

        long minutes = Math.Abs(offsetSeconds) / 60;
        string hours = (offsetSeconds < 0 ? "-" : "+") + (minutes / 60).ToString("00", CultureInfo.InvariantCulture);
        return minutes % 60 == 0 ? hours : hours + (minutes % 60).ToString("00", CultureInfo.InvariantCulture);
    }
}
