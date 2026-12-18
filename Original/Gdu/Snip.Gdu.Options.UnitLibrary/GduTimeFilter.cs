using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// gdu's time filter values (<c>internal/timefilter</c>): <c>--since</c> and <c>--until</c> take an
/// RFC3339 timestamp or <c>YYYY-MM-DD</c>; <c>--max-age</c> and <c>--min-age</c> a duration such
/// as <c>7d</c>, <c>2h30m</c> or <c>1y2mo</c>, which become instants before <c>now</c>.
/// </summary>
/// <param name="Since">The lower bounds: an item's mtime must be at or after each.</param>
/// <param name="Until">The upper bounds: an item's mtime must be at or before each.</param>
public sealed record GduTimeFilter(IReadOnlyList<GduTimeBound> Since, IReadOnlyList<GduTimeBound> Until)
{
    private const long NanosecondsPerSecond = 1_000_000_000L;

    // Tried in this order, so "mo" wins over "m", as gdu's ([0-9]+)(mo|s|m|h|d|w|y) does.
    private static readonly (string Unit, long Nanoseconds)[] Units =
    [
        ("mo", 30 * 24 * 3600 * NanosecondsPerSecond),
        ("s", NanosecondsPerSecond),
        ("m", 60 * NanosecondsPerSecond),
        ("h", 3600 * NanosecondsPerSecond),
        ("d", 24 * 3600 * NanosecondsPerSecond),
        ("w", 7 * 24 * 3600 * NanosecondsPerSecond),
        ("y", 365 * 24 * 3600 * NanosecondsPerSecond),
    ];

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

        GduTimeBound? bound = ReadTimestamp(text) ?? ReadDate(text);
        if (bound is null)
        {
            return $"invalid time filter: invalid {flag} value: invalid time value {GoQuote.Quote(text)}. Use RFC3339 timestamp or YYYY-MM-DD";
        }

        bounds.Add(bound);
        return null;
    }

    private static GduTimeBound? ReadTimestamp(string text)
    {
        if (!GduRfc3339.IsTimestamp(text) || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset instant))
        {
            return null;
        }

        return new GduTimeBound(instant.ToUniversalTime(), null);
    }

    private static GduTimeBound? ReadDate(string text)
    {
        if (text.Length != 10 || !DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return null;
        }

        return new GduTimeBound(null, date);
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

    /// <summary>
    /// gdu's <c>parseDuration</c>: the whole value, spaces removed and lower-cased, must be a run of
    /// <c>[0-9]+(mo|s|m|h|d|w|y)</c> parts; only then is each number read.
    /// </summary>
    private static string? ParseDuration(string text, out long nanoseconds)
    {
        nanoseconds = 0;
        string input = text.Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant();
        List<(string Number, long UnitNanoseconds)>? parts = SplitDuration(input);
        if (parts is null)
        {
            return $"invalid duration format {GoQuote.Quote(input)}. Use combinations like 7d, 2h30m, 1y2mo";
        }

        foreach ((string number, long unitNanoseconds) in parts)
        {
            if (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long count))
            {
                return $"invalid number in duration: {number}";
            }

            // Go's time.Duration arithmetic wraps on overflow rather than failing.
            nanoseconds = unchecked(nanoseconds + (count * unitNanoseconds));
        }

        return null;
    }

    /// <summary>Splits <paramref name="input"/> into its parts, or returns null when it is not wholly made of them.</summary>
    private static List<(string Number, long UnitNanoseconds)>? SplitDuration(string input)
    {
        List<(string Number, long UnitNanoseconds)> parts = [];
        int position = 0;
        do
        {
            int start = position;
            while (position < input.Length && char.IsAsciiDigit(input[position]))
            {
                position++;
            }

            int unit = UnitAt(input, position);
            if (position == start || unit < 0)
            {
                return null;
            }

            parts.Add((input[start..position], Units[unit].Nanoseconds));
            position += Units[unit].Unit.Length;
        }
        while (position < input.Length);

        return parts;
    }

    private static int UnitAt(string input, int position) =>
        Array.FindIndex(Units, candidate => input.AsSpan(position).StartsWith(candidate.Unit, StringComparison.Ordinal));
}
