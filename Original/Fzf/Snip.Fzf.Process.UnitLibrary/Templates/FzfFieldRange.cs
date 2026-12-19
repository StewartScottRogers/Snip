using System.Globalization;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// One field index expression (<c>1</c>, <c>-1</c>, <c>2..4</c>, <c>..2</c>, <c>2..</c>, <c>..</c>),
/// translated from <c>Range</c>, <c>newRange</c>, <c>ParseRange</c> and <c>splitNth</c> in fzf 0.76.0's
/// <c>src/tokenizer.go</c> and <c>src/options.go</c> (MIT). An open end is <see cref="Open"/> (zero).
/// </summary>
/// <param name="Begin">The first field, counted from one, negative from the end, or <see cref="Open"/>.</param>
/// <param name="End">The last field, counted from one, negative from the end, or <see cref="Open"/>.</param>
internal sealed record FzfFieldRange(long Begin, long End)
{
    /// <summary>fzf's <c>rangeEllipsis</c>: an open end.</summary>
    internal const long Open = 0;

    private const string Ellipsis = "..";

    /// <summary>Reads a comma-separated list of expressions, as fzf's <c>splitNth</c>.</summary>
    /// <param name="text">The list.</param>
    /// <returns>The ranges, or <see langword="null"/> when any expression is invalid.</returns>
    internal static IReadOnlyList<FzfFieldRange>? ParseList(string text)
    {
        List<FzfFieldRange> ranges = [];
        foreach (string expression in text.Split(','))
        {
            FzfFieldRange? range = Parse(expression);
            if (range is null)
            {
                return null;
            }

            ranges.Add(range);
        }

        return ranges;
    }

    /// <summary>Reads one expression, as fzf's <c>ParseRange</c>.</summary>
    /// <param name="text">The expression.</param>
    /// <returns>The range, or <see langword="null"/> when it is invalid.</returns>
    internal static FzfFieldRange? Parse(string text)
    {
        if (text == Ellipsis)
        {
            return Of(Open, Open);
        }

        if (text.StartsWith(Ellipsis, StringComparison.Ordinal))
        {
            return OpenBegin(text[2..]);
        }

        if (text.EndsWith(Ellipsis, StringComparison.Ordinal))
        {
            return OpenEnd(text[..^2]);
        }

        return text.Contains(Ellipsis, StringComparison.Ordinal) ? ParseBounded(text) : Single(text);
    }

    private static FzfFieldRange? OpenBegin(string end) => NonZero(end) is long value ? Of(Open, value) : null;

    private static FzfFieldRange? OpenEnd(string begin) => NonZero(begin) is long value ? Of(value, Open) : null;

    private static FzfFieldRange? Single(string index) => NonZero(index) is long value ? Of(value, value) : null;

    private static FzfFieldRange? ParseBounded(string text)
    {
        string[] bounds = text.Split(Ellipsis);
        if (bounds.Length != 2 || NonZero(bounds[0]) is not long begin || NonZero(bounds[1]) is not long end || (begin < 0 && end > 0))
        {
            return null;
        }

        return Of(begin, end);
    }

    // Go's strconv.Atoi, refusing zero as fzf does.
    private static long? NonZero(string text) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value) && value != 0 ? value : null;

    // fzf's newRange: "1.." and "..-1" are open ends.
    private static FzfFieldRange Of(long begin, long end) => new(begin == 1 && end != 1 ? Open : begin, end == -1 ? Open : end);
}
