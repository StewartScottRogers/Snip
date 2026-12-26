using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Gdu.Options;

/// <summary>
/// gdu's time filter values (<c>internal/timefilter</c>): <c>--since</c> and <c>--until</c> take an
/// RFC3339 timestamp or <c>YYYY-MM-DD</c>; <c>--max-age</c> and <c>--min-age</c> a duration such
/// as <c>7d</c>, <c>2h30m</c> or <c>1y2mo</c>, which become instants before <c>now</c>.
/// </summary>
/// <param name="Since">The lower bounds: an item's mtime must be at or after each.</param>
/// <param name="Until">The upper bounds: an item's mtime must be at or before each.</param>
public sealed partial record GduTimeFilter(IReadOnlyList<GduTimeBound> Since, IReadOnlyList<GduTimeBound> Until)
{
    /// <summary>Whether no bound is set.</summary>
    public bool IsEmpty => Since.Count == 0 && Until.Count == 0;

    /// <summary>
    /// Parses the four values of <paramref name="options"/> at <paramref name="now"/>; returns the
    /// filter, or null with gdu's message (<c>invalid time filter: invalid --since value: ...</c>)
    /// in <paramref name="error"/>.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="now">The current time.</param>
    /// <param name="error">gdu's error message, or null.</param>
    public static GduTimeFilter? Parse(GduOptions options, DateTimeOffset now, out string? error)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<GduTimeBound> since = [];
        List<GduTimeBound> until = [];
        error = AddTime(options.Since, "--since", since)
            ?? AddTime(options.Until, "--until", until)
            ?? AddAge(options.MaxAge, "--max-age", now, since)
            ?? AddAge(options.MinAge, "--min-age", now, until);
        return error is null ? new GduTimeFilter(since, until) : null;
    }

    private static string? AddTime(string text, string flag, List<GduTimeBound> bounds)
    {
        if (text.Length == 0)
        {
            return null;
        }

        if (Rfc3339().IsMatch(text) && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset instant))
        {
            bounds.Add(new GduTimeBound(instant.ToUniversalTime(), null));
            return null;
        }

        if (text.Length == 10 && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            bounds.Add(new GduTimeBound(null, date));
            return null;
        }

        return $"invalid time filter: invalid {flag} value: invalid time value {GoQuote.Quote(text)}. Use RFC3339 timestamp or YYYY-MM-DD";
    }

    private static string? AddAge(string text, string flag, DateTimeOffset now, List<GduTimeBound> bounds)
    {
        if (text.Length == 0)
        {
            return null;
        }

        string? error = ParseDuration(text, out long nanoseconds);
        if (error is not null)
        {
            return $"invalid time filter: invalid {flag} value: {error}";
        }

        long ticks = nanoseconds / TimeSpan.NanosecondsPerTick;
        long earliest = now.UtcTicks - DateTimeOffset.MinValue.UtcTicks;
        long latest = DateTimeOffset.MaxValue.UtcTicks - now.UtcTicks;
        long offset = Math.Clamp(-ticks, -earliest, latest);
        bounds.Add(new GduTimeBound(now.ToUniversalTime().AddTicks(offset), null));
        return null;
    }

    private static string? ParseDuration(string text, out long nanoseconds)
    {
        nanoseconds = 0;
        string input = text.Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant();
        MatchCollection parts = DurationPart().Matches(input);
        if (parts.Count == 0 || parts.Sum(part => part.Length) != input.Length)
        {
            return $"invalid duration format {GoQuote.Quote(input)}. Use combinations like 7d, 2h30m, 1y2mo";
        }

        foreach (Match part in parts)
        {
            if (!long.TryParse(part.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long count))
            {
                return $"invalid number in duration: {part.Groups[1].Value}";
            }

            // Go's time.Duration arithmetic wraps on overflow rather than failing.
            nanoseconds = unchecked(nanoseconds + (count * UnitNanoseconds(part.Groups[2].Value)));
        }

        return null;
    }

    private static long UnitNanoseconds(string unit) => unit switch
    {
        "s" => 1_000_000_000L,
        "m" => 60 * 1_000_000_000L,
        "h" => 3600 * 1_000_000_000L,
        "d" => 24 * 3600 * 1_000_000_000L,
        "w" => 7 * 24 * 3600 * 1_000_000_000L,
        "mo" => 30 * 24 * 3600 * 1_000_000_000L,
        _ => 365 * 24 * 3600 * 1_000_000_000L,
    };

    [GeneratedRegex(@"([0-9]+)(mo|s|m|h|d|w|y)")]
    private static partial Regex DurationPart();

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]+)?(Z|[+-][0-9]{2}:[0-9]{2})$")]
    private static partial Regex Rfc3339();
}
