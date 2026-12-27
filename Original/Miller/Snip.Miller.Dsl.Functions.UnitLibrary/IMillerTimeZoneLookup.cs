namespace Snip.Miller.Dsl.Functions;

/// <summary>Finds a time zone by the name a <c>TZ</c> value or a zone argument gives, such as <c>Asia/Tokyo</c>.</summary>
public interface IMillerTimeZoneLookup
{
    /// <summary>Finds the time zone named <paramref name="name"/>.</summary>
    /// <param name="name">The zone name.</param>
    /// <returns>
    /// The zone, or <see langword="null"/> when there is no such zone or no zone database (the pinned
    /// Windows mlr answers <c>(error)</c> then).
    /// </returns>
    TimeZoneInfo? FindTimeZone(string name);

    /// <summary>Finds the tz database's abbreviation, such as <c>IST</c>, that the zone named <paramref name="name"/> has at an instant.</summary>
    /// <param name="name">The zone name.</param>
    /// <param name="epochSeconds">The instant, in seconds since the epoch.</param>
    /// <param name="offsetSeconds">The zone's offset from UTC at that instant, which tells standard time from daylight time after the zone's last listed change.</param>
    /// <returns>The abbreviation, or <see langword="null"/> when the lookup cannot tell it, as the one given here never can.</returns>
    string? FindAbbreviation(string name, long epochSeconds, long offsetSeconds) => null;

    /// <summary>Finds the zone named <paramref name="name"/> in a time-zone database the run was told of, which goes before <see cref="FindTimeZone"/>.</summary>
    /// <param name="name">The zone name.</param>
    /// <returns>
    /// What gives the zone's offset from UTC and its abbreviation at an instant, in seconds since the epoch, or <see langword="null"/>
    /// when no such database has the zone, as the lookup given here never has.
    /// </returns>
    Func<long, (long OffsetSeconds, string Abbreviation)>? FindDatabaseZone(string name) => null;
}
