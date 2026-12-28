using System.Diagnostics.CodeAnalysis;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// The C library calls one jq-1.8.2 release build's date builtins make, with what jq does around each call on that
/// platform (<c>jv2tm</c>, <c>my_mktime</c>, <c>set_tm_wday</c> and <c>set_tm_yday</c> in builtin.c).
/// </summary>
/// <param name="zone">The time zone local time is in, as the C library reads it from the system or <c>TZ</c>.</param>
internal abstract class JqCLibrary(TimeZoneInfo zone)
{
    /// <summary>Gets the time zone local time is in.</summary>
    public TimeZoneInfo Zone { get; } = zone ?? throw new ArgumentNullException(nameof(zone));

    /// <summary>Gets the C library a platform's jq runs on.</summary>
    /// <param name="platform">The platform.</param>
    /// <param name="zone">The time zone local time is in, unless the platform's C library finds another.</param>
    /// <param name="zoneVariable">The value of <c>TZ</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="zoneSource">Where Linux and macOS find zone files, or <see langword="null"/> to answer from <paramref name="zone"/> alone.</param>
    /// <param name="timeLocale">The locale <c>LC_TIME</c> is in, or <see langword="null"/> for the C locale, read on macOS only.</param>
    /// <returns>The library.</returns>
    public static JqCLibrary For(
        JqDatePlatform platform, TimeZoneInfo zone, string? zoneVariable = null, JqZoneSource? zoneSource = null, string? timeLocale = null) => platform switch
        {
            JqDatePlatform.Windows => new JqWindowsCLibrary(zone, zoneVariable),
            JqDatePlatform.MacOS or JqDatePlatform.MacOSX64 => new JqAppleCLibrary(
                zone, isNaNZero: platform == JqDatePlatform.MacOS, zoneSource is null ? null : JqLocalZone.OfApple(zoneVariable, zoneSource), timeLocale),
            _ => new JqGlibcCLibrary(zone, zoneSource is null ? null : JqLocalZone.OfGlibc(zoneVariable, zoneSource)),
        };

    /// <summary>Gets jq's error for an input of <c>gmtime</c> or <c>localtime</c> that is not a number.</summary>
    /// <param name="function">The builtin's name.</param>
    /// <returns>The error's text.</returns>
    public abstract string NumericInputsMessage(string function);

    /// <summary>Converts seconds to UTC fields as jq's <c>gmtime</c> does: the number truncated toward zero.</summary>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <param name="time">The fields, when the library can convert the second.</param>
    /// <returns>Whether it can.</returns>
    public abstract bool TryUniversal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time);

    /// <summary>Converts seconds to local fields as jq's <c>localtime</c> does: the number truncated toward zero.</summary>
    /// <param name="seconds">The seconds since the epoch.</param>
    /// <param name="time">The fields, when the library can convert the second.</param>
    /// <returns>Whether it can.</returns>
    public abstract bool TryLocal(double seconds, [NotNullWhen(true)] out JqBrokenDownTime? time);

    /// <summary>Gets the seconds UTC fields name, normalising fields out of range, or -1 when the library cannot.</summary>
    /// <param name="time">The fields.</param>
    /// <returns>The seconds, or -1.</returns>
    public abstract long MakeUniversal(JqBrokenDownTime time);

    /// <summary>Formats UTC fields as jq's <c>strftime/1</c> does.</summary>
    /// <param name="time">The fields, which the call may normalise in place.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text, or <see langword="null"/> where jq reports "unknown system failure".</returns>
    public abstract string? FormatUniversal(JqBrokenDownTime time, string format);

    /// <summary>Formats local fields as jq's <c>strflocaltime/1</c> does.</summary>
    /// <param name="time">The fields, which the call may normalise in place.</param>
    /// <param name="format">The format.</param>
    /// <returns>The text, or <see langword="null"/> where jq reports "unknown system failure".</returns>
    public abstract string? FormatLocal(JqBrokenDownTime time, string format);

    /// <summary>Parses text as jq's <c>strptime/1</c> does, with the day of the week and of the year jq leaves.</summary>
    /// <param name="text">The text.</param>
    /// <param name="format">The format.</param>
    /// <returns>
    /// The fields and the unread text, which starts with a blank, or <see langword="null"/> when the text does not match.
    /// </returns>
    public abstract (JqBrokenDownTime Time, string Remainder)? Parse(string text, string format);
}
