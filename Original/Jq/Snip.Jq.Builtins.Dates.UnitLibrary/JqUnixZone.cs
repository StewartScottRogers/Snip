namespace Snip.Jq.Builtins.Dates;

/// <summary>The local time zone of jq's Linux or macOS build: what its C library's <c>localtime</c> and <c>tzname</c> say.</summary>
internal abstract class JqUnixZone
{
    /// <summary>Gets the abbreviation of standard time, <c>tzname[0]</c>.</summary>
    public abstract string StandardName { get; }

    /// <summary>Gets the abbreviation of daylight saving time, <c>tzname[1]</c>.</summary>
    public abstract string DaylightName { get; }

    /// <summary>Gets the offset of standard time in seconds, positive east of Greenwich.</summary>
    public abstract long StandardOffsetSeconds { get; }

    /// <summary>Gets what the zone's clocks show at an instant.</summary>
    /// <param name="seconds">Seconds since the epoch, any value.</param>
    /// <returns>The offset, whether it is daylight saving time, and the abbreviation.</returns>
    public abstract JqZoneMoment At(long seconds);
}
