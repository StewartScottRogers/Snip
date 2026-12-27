namespace Snip.Jq.Builtins.Dates;

/// <summary>What a zone's clocks show at one instant: <c>tm_gmtoff</c>, <c>tm_isdst</c> and <c>tm_zone</c>.</summary>
/// <param name="OffsetSeconds">The offset from UTC in seconds, positive east of Greenwich.</param>
/// <param name="IsDaylightSaving">Whether it is daylight saving time.</param>
/// <param name="Abbreviation">The zone's abbreviation.</param>
internal readonly record struct JqZoneMoment(long OffsetSeconds, bool IsDaylightSaving, string Abbreviation);
