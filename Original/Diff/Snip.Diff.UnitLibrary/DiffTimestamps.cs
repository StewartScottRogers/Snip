using System.Globalization;

namespace Snip.Diff;

/// <summary>
/// The time a unified header gives, such as <c>2026-12-30 22:36:50.492751000 +0000</c>, in the zone <c>TZ</c> names, or the
/// system's when it is not set. .NET keeps 100 ns, so the last two of the nine digits are always 0.
/// </summary>
internal sealed class DiffTimestamps(Func<string, string?> readVariable, TimeZoneInfo local)
{
    private readonly TimeZoneInfo zone = ZoneOf(readVariable("TZ"), local);
    private readonly bool traditional = IsTraditional(readVariable);

    /// <summary>
    /// Writes a time as a context header gives it: in the C or POSIX locale as C's <c>asctime</c> does, in any other as a unified
    /// header does.
    /// </summary>
    /// <param name="utc">The time, in UTC.</param>
    /// <returns>The time.</returns>
    public string FormatContext(DateTime utc)
    {
        if (!traditional)
        {
            return Format(utc);
        }

        DateTime there = utc + zone.GetUtcOffset(utc);
        string day = there.Day.ToString(CultureInfo.InvariantCulture).PadLeft(2);
        return string.Create(CultureInfo.InvariantCulture, $"{there:ddd MMM} {day} {there:HH:mm:ss yyyy}");
    }

    // The locale of times: LC_ALL, else LC_TIME, else LANG; C when none is set.
    private static bool IsTraditional(Func<string, string?> readVariable) =>
        new[] { "LC_ALL", "LC_TIME", "LANG" }.Select(readVariable).FirstOrDefault(value => !string.IsNullOrEmpty(value))
            is null or "C" or "POSIX";


    /// <summary>Writes a time.</summary>
    /// <param name="utc">The time, in UTC.</param>
    /// <returns>The date, the time and the offset.</returns>
    public string Format(DateTime utc)
    {
        TimeSpan offset = zone.GetUtcOffset(utc);
        DateTime there = utc + offset;
        char sign = offset < TimeSpan.Zero ? '-' : '+';
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{there:yyyy-MM-dd HH:mm:ss.fffffff}00 {sign}{Math.Abs(offset.Hours):00}{Math.Abs(offset.Minutes):00}");
    }

    // A zone's name, or a fixed offset; anything else is UTC, as in C.
    private static TimeZoneInfo ZoneOf(string? variable, TimeZoneInfo local)
    {
        if (variable is null)
        {
            return local;
        }

        string name = variable.TrimStart(':');
        return TimeZoneInfo.TryFindSystemTimeZoneById(name, out TimeZoneInfo? named) ? named : FixedZoneOf(name);
    }

    // Such as UTC0 or XYZ-5:30: at least three letters, then the offset.
    private static TimeZoneInfo FixedZoneOf(string name)
    {
        int letters = name.TakeWhile(char.IsAsciiLetter).Count();
        return letters >= 3 && OffsetOf(name[letters..]) is { } offset
            ? TimeZoneInfo.CreateCustomTimeZone(name, offset, name, name)
            : TimeZoneInfo.Utc;
    }

    // An offset as TZ writes it, whose sign is the other way round from the zone's.
    private static TimeSpan? OffsetOf(string text)
    {
        bool east = text.StartsWith('-');
        TimeSpan? time = TimeOf(east || text.StartsWith('+') ? text[1..] : text);
        return east ? time : -time;
    }

    // Hours, and minutes after a colon.
    private static TimeSpan? TimeOf(string text)
    {
        string[] parts = text.Split(':');
        if (parts.Length > 2 || Number(parts[0], 13) is not { } hours)
        {
            return null;
        }

        return Number(parts.ElementAtOrDefault(1) ?? "0", 59) is { } minutes ? new TimeSpan(hours, minutes, 0) : null;
    }

    private static int? Number(string digits, int largest) =>
        int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number <= largest ? number : null;
}
