using System.Globalization;

namespace Snip.Fzf.Options;

/// <summary>Parses fzf's field index expressions (<c>-n</c>, <c>--with-nth</c>, <c>--accept-nth</c>, <c>--id-nth</c>).</summary>
internal static class FzfFieldExpressions
{
    private const string Ellipsis = "..";

    /// <summary>Parses a comma-separated list of ranges, or fails with <c>invalid format: VALUE</c>.</summary>
    public static IReadOnlyList<FzfFieldRange> ParseRanges(string value) =>
        TryParseRanges(value) ?? throw new FzfOptionsException($"invalid format: {value}");

    /// <summary>
    /// Parses <c>--with-nth</c> or <c>--accept-nth</c>: a range list, or a template holding at least one
    /// <c>{N}</c> or <c>{n}</c> placeholder.
    /// </summary>
    public static FzfFieldSelection ParseSelection(string value)
    {
        IReadOnlyList<FzfFieldRange>? ranges = TryParseRanges(value);
        if (ranges is null && !HasPlaceholder(value))
        {
            throw new FzfOptionsException($"template should include at least 1 placeholder: {value}");
        }

        return new FzfFieldSelection(value, ranges);
    }

    /// <summary>Parses a comma-separated list of ranges, or gives <see langword="null"/> when one is malformed.</summary>
    public static IReadOnlyList<FzfFieldRange>? TryParseRanges(string value)
    {
        List<FzfFieldRange> ranges = [];
        foreach (string part in value.Split(','))
        {
            FzfFieldRange? range = TryParseRange(part);
            if (range is null)
            {
                return null;
            }

            ranges.Add(range);
        }

        return ranges;
    }

    private static bool HasPlaceholder(string value)
    {
        int open = value.IndexOf('{', StringComparison.Ordinal);
        while (open >= 0)
        {
            int close = value.IndexOf('}', open + 1);
            if (close < 0)
            {
                return false;
            }

            string inner = value[(open + 1)..close];
            if (inner == "n" || TryParseRanges(inner) is not null)
            {
                return true;
            }

            open = value.IndexOf('{', open + 1);
        }

        return false;
    }

    private static FzfFieldRange? TryParseRange(string part)
    {
        int ellipsis = part.IndexOf(Ellipsis, StringComparison.Ordinal);
        if (ellipsis < 0)
        {
            return TryParseIndex(part, out int index) ? new FzfFieldRange(index, index) : null;
        }

        string begin = part[..ellipsis];
        string end = part[(ellipsis + Ellipsis.Length)..];
        bool beginValid = TryParseBound(begin, out int? first);
        bool endValid = TryParseBound(end, out int? last);
        return beginValid && endValid ? new FzfFieldRange(first, last) : null;
    }

    private static bool TryParseBound(string text, out int? bound)
    {
        bound = null;
        if (text.Length == 0)
        {
            return true;
        }

        bool valid = TryParseIndex(text, out int index);
        bound = index;
        return valid;
    }

    private static bool TryParseIndex(string text, out int index)
    {
        index = 0;
        string digits = text.StartsWith('-') ? text[1..] : text;
        return digits.Length > 0
            && digits.All(char.IsAsciiDigit)
            && int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out index)
            && index != 0;
    }
}
