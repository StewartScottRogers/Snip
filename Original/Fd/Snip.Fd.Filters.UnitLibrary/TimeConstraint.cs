using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fd.Filters;

/// <summary>
/// One of fd's <c>--changed-within</c> or <c>--changed-before</c> constraints. Its value is a
/// duration back from now (<see cref="HumanDuration"/>), a date <c>YYYY-MM-DD</c> with an optional
/// time <c>HH:MM</c>, <c>HH:MM:SS</c> or <c>HH:MM:SS.fff</c> after a space or <c>T</c> and an optional
/// zone <c>Z</c> or <c>±HH:MM</c> (local time without one; midnight without a time), or <c>@</c> and
/// Unix seconds. The comparison is strict: a file modified exactly at the reference time meets neither.
/// </summary>
/// <param name="Kind">Which side of <paramref name="Reference"/> is kept.</param>
/// <param name="Reference">The reference time.</param>
public sealed record TimeConstraint(TimeConstraintKind Kind, DateTimeOffset Reference)
{
    private static readonly string[] LocalFormats =
    [
        "yyyy-MM-dd",
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
    ];

    /// <summary>Reads a <c>--changed-within</c> or <c>--changed-before</c> value.</summary>
    /// <param name="text">The value as given.</param>
    /// <param name="kind">Which option it was given to.</param>
    /// <param name="clock">The clock giving now and the local time zone.</param>
    /// <param name="constraint">The constraint, or null when <paramref name="text"/> is not valid.</param>
    /// <returns>Whether <paramref name="text"/> is a valid date or duration.</returns>
    public static bool TryParse(string text, TimeConstraintKind kind, TimeProvider clock, out TimeConstraint? constraint)
    {
        ArgumentNullException.ThrowIfNull(clock);
        constraint = null;
        if (!TryParseReference(text, clock, out DateTimeOffset reference))
        {
            return false;
        }

        constraint = new TimeConstraint(kind, reference);
        return true;
    }

    /// <summary>Whether <paramref name="entry"/> was modified on the side of the reference time kept.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsSatisfiedBy(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Kind == TimeConstraintKind.ChangedBefore
            ? entry.LastWriteTime < Reference
            : entry.LastWriteTime > Reference;
    }

    private static bool TryParseReference(string text, TimeProvider clock, out DateTimeOffset reference)
    {
        DateTimeOffset now = clock.GetUtcNow();
        if (HumanDuration.TryParse(text, out TimeSpan duration))
        {
            reference = now.UtcTicks >= duration.Ticks ? now - duration : DateTimeOffset.MinValue;
            return now.UtcTicks >= duration.Ticks;
        }

        return text.StartsWith('@')
            ? TryParseUnixSeconds(text[1..], out reference)
            : TryParseDate(text, clock.LocalTimeZone, out reference);
    }

    private static bool TryParseUnixSeconds(string text, out DateTimeOffset reference)
    {
        reference = DateTimeOffset.MinValue;
        bool isNumber = long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long seconds);
        bool inRange = isNumber && seconds >= DateTimeOffset.MinValue.ToUnixTimeSeconds() && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds();
        if (inRange)
        {
            reference = DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        return inRange;
    }

    private static bool TryParseDate(string text, TimeZoneInfo zone, out DateTimeOffset reference)
    {
        reference = DateTimeOffset.MinValue;
        Match match = DatePattern.Match(text);
        if (!match.Success
            || !DateTime.TryParseExact(match.Groups["local"].Value.Replace(' ', 'T'), LocalFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime local))
        {
            return false;
        }

        string offset = match.Groups["zone"].Value;
        reference = new DateTimeOffset(local, OffsetOf(offset, local, zone));
        return true;
    }

    private static TimeSpan OffsetOf(string zone, DateTime local, TimeZoneInfo localZone) => zone switch
    {
        "" => localZone.GetUtcOffset(local),
        "Z" => TimeSpan.Zero,
        _ => TimeSpan.ParseExact(zone[1..], "hh\\:mm", CultureInfo.InvariantCulture) * (zone[0] == '-' ? -1 : 1),
    };

    private static readonly Regex DatePattern = new("^(?<local>[0-9]{4}-[0-9]{2}-[0-9]{2}(?:[ T][0-9]{2}:[0-9]{2}(?::[0-9]{2}(?:\\.[0-9]{1,7})?)?)?)(?<zone>Z|[+-][0-9]{2}:[0-9]{2})?$", RegexOptions.CultureInvariant);
}
