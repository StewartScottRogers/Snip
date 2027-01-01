using System.Globalization;

namespace Snip.Fzf.Options;

/// <summary>A duration as Go's <c>time.ParseDuration</c> reads it, which is how fzf reads <c>--bench</c>.</summary>
internal static class FzfDuration
{
    // Go counts a duration in nanoseconds in 64 bits; a tick is 100 of them.
    private const long LongestNanoseconds = long.MaxValue;
    private const int NanosecondsPerTick = 100;

    // "ms" stands before "m", so that it is not read as minutes. The two spellings of micro are the micro sign and the Greek mu.
    private static readonly (string Name, long Nanoseconds)[] Units =
    [
        ("ns", 1), ("us", 1_000), ("\u00b5s", 1_000), ("\u03bcs", 1_000), ("ms", 1_000_000),
        ("s", 1_000_000_000), ("m", 60_000_000_000), ("h", 3_600_000_000_000),
    ];

    /// <summary>
    /// Parses <c>0</c>, or an optional sign and numbers each with a unit (<c>ns</c>, <c>us</c>, <c>µs</c>, <c>μs</c>, <c>ms</c>,
    /// <c>s</c>, <c>m</c>, <c>h</c>), such as <c>1h30m</c> or <c>-.5s</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The duration, one shorter than a tick rounded away from zero, or <see langword="null"/> when the text is not one.</returns>
    public static TimeSpan? Parse(string text)
    {
        string unsigned = text.StartsWith('-') || text.StartsWith('+') ? text[1..] : text;
        if (unsigned == "0")
        {
            return TimeSpan.Zero;
        }

        return Total(unsigned) is decimal nanoseconds ? ToTimeSpan(text.StartsWith('-') ? -nanoseconds : nanoseconds) : null;
    }

    private static decimal? Total(string terms)
    {
        decimal total = 0;
        int at = 0;
        do
        {
            if (Term(terms, ref at) is not decimal term || (total += term) > LongestNanoseconds)
            {
                return null;
            }
        }
        while (at < terms.Length);

        return total;
    }

    // The nanoseconds of the number and unit that start at a position, which moves past them.
    private static decimal? Term(string terms, ref int at)
    {
        if (Number(terms, ref at) is not decimal number || UnitAt(terms, at) is not (string name, long nanoseconds) || number > LongestNanoseconds / nanoseconds)
        {
            return null;
        }

        at += name.Length;
        return decimal.Truncate(number * nanoseconds);
    }

    // The digits and decimal point at a position, which moves past them; null when they are no number.
    private static decimal? Number(string terms, ref int at)
    {
        int start = at;
        while (at < terms.Length && (char.IsAsciiDigit(terms[at]) || terms[at] == '.'))
        {
            at++;
        }

        return decimal.TryParse(terms.AsSpan(start, at - start), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number) ? number : null;
    }

    private static (string Name, long Nanoseconds)? UnitAt(string terms, int at)
    {
        foreach ((string Name, long Nanoseconds) unit in Units)
        {
            if (terms.AsSpan(at).StartsWith(unit.Name, StringComparison.Ordinal))
            {
                return unit;
            }
        }

        return null;
    }

    private static TimeSpan ToTimeSpan(decimal nanoseconds)
    {
        long ticks = (long)(nanoseconds / NanosecondsPerTick);
        return TimeSpan.FromTicks(ticks != 0 ? ticks : Math.Sign(nanoseconds));
    }
}
