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
}
