namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The time zone the Windows C runtime's local-time functions use: the one the <c>TZ</c> variable describes
/// (<see cref="JqWindowsVariableZone"/>), or the system's when it is unset or empty (<see cref="JqWindowsSystemZone"/>).
/// </summary>
internal abstract class JqWindowsZone
{
    /// <summary>Gets the name <c>%Z</c> writes outside daylight saving time.</summary>
    public abstract string StandardName { get; }

    /// <summary>Gets the name <c>%Z</c> writes in daylight saving time, empty when <c>TZ</c> gives none.</summary>
    public abstract string DaylightName { get; }

    /// <summary>Gets the offset from UTC outside daylight saving time, positive east of it.</summary>
    public abstract TimeSpan StandardOffset { get; }

    /// <summary>Gets the offset from UTC in daylight saving time, which the runtime has even where the zone never is in it.</summary>
    public abstract TimeSpan DaylightOffset { get; }

    /// <summary>Gets the zone the runtime uses.</summary>
    /// <param name="variable">The value of <c>TZ</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="systemZone">The system's time zone.</param>
    /// <returns>The zone.</returns>
    public static JqWindowsZone For(string? variable, TimeZoneInfo systemZone) =>
        string.IsNullOrEmpty(variable) ? new JqWindowsSystemZone(systemZone) : JqWindowsVariableZone.Parse(variable);

    /// <summary>Gets the offset that applies at an instant.</summary>
    /// <param name="universalSeconds">Seconds since the epoch, within the range <c>localtime</c> accepts.</param>
    /// <returns>The offset from UTC, and whether it is daylight saving time.</returns>
    public abstract (TimeSpan Offset, bool IsDaylightSaving) At(long universalSeconds);

    /// <summary>Gets the instant <c>mktime</c> finds for a local time, with <c>tm_isdst</c> of -1.</summary>
    /// <param name="wallSeconds">The local time, as seconds since 1970-01-01T00:00:00 local time.</param>
    /// <returns>Seconds since the epoch; out of <c>localtime</c>'s range when the local time is.</returns>
    public abstract long UniversalSecondsOfWallClock(long wallSeconds);
}
