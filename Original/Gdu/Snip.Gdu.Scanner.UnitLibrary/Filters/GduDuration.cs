namespace Snip.Gdu.Scanner.Filters;

/// <summary>Parses gdu's <c>--max-age</c> and <c>--min-age</c> durations: number and unit pairs, <c>s</c>, <c>m</c>, <c>h</c>, <c>d</c> (24h), <c>w</c> (7d), <c>mo</c> (30d) and <c>y</c> (365d).</summary>
public static class GduDuration
{
    private const long NanosecondsPerSecond = 1_000_000_000;

    private static readonly Dictionary<string, long> UnitSeconds = new(StringComparer.Ordinal)
    {
        ["s"] = 1,
        ["m"] = 60,
        ["h"] = 3600,
        ["d"] = 86400,
        ["w"] = 7 * 86400,
        ["mo"] = 30 * 86400,
        ["y"] = 365 * 86400,
    };

    /// <summary>Parses a duration, such as <c>7d</c>, <c>2h30m</c> or <c>1y2mo</c>, case-insensitively and ignoring spaces.</summary>
    /// <param name="text">The duration as given.</param>
    /// <returns>The duration in nanoseconds, wrapping on overflow as Go's <c>time.Duration</c> does.</returns>
    /// <exception cref="FormatException">The text is not a duration; the message is gdu's.</exception>
    public static long ParseNanoseconds(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            throw new FormatException("empty duration");
        }

        string input = text.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        List<(string Digits, string Unit)> parts = Split(input)
            ?? throw new FormatException($"invalid duration format {IgnoredDirectoryPatternFilter.GoQuote(input)}. Use combinations like 7d, 2h30m, 1y2mo");
        long total = 0;
        foreach ((string digits, string unit) in parts)
        {
            total = unchecked(total + (Number(digits) * UnitSeconds[unit] * NanosecondsPerSecond));
        }

        return total;
    }

    /// <summary>Splits the input into number and unit pairs that cover all of it, as gdu's <c>(\d+)(mo|s|m|h|d|w|y)</c> must.</summary>
    private static List<(string Digits, string Unit)>? Split(string input)
    {
        List<(string Digits, string Unit)> parts = [];
        int position = 0;
        while (position < input.Length)
        {
            int unitStart = DigitsEnd(input, position);
            string unit = UnitAt(input, unitStart);
            if (unitStart == position || unit.Length == 0)
            {
                return null;
            }

            parts.Add((input[position..unitStart], unit));
            position = unitStart + unit.Length;
        }

        return parts.Count == 0 ? null : parts;
    }

    private static int DigitsEnd(string input, int position)
    {
        while (position < input.Length && char.IsAsciiDigit(input[position]))
        {
            position++;
        }

        return position;
    }

    private static string UnitAt(string input, int position)
    {
        if (string.CompareOrdinal(input, position, "mo", 0, 2) == 0)
        {
            return "mo";
        }

        string single = position < input.Length ? input[position].ToString() : string.Empty;
        return UnitSeconds.ContainsKey(single) ? single : string.Empty;
    }

    private static long Number(string digits) =>
        long.TryParse(digits, out long value) ? value : throw new FormatException($"invalid number in duration: {digits}");
}
