using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>
/// Parses fzf's field index expressions (<c>-n</c>, <c>--with-nth</c>, <c>--accept-nth</c>, <c>--id-nth</c>), translated
/// from <c>ParseRange</c>, <c>splitNth</c> and <c>nthTransformer</c> in fzf 0.76.0's <c>src/tokenizer.go</c> and
/// <c>src/options.go</c> (MIT).
/// </summary>
internal static class FzfFieldExpressions
{
    private const string Ellipsis = "..";

    // fzf's own expressions; their ",-." is the range of the three characters ',', '-' and '.'.
    private static readonly Regex IndexCharactersOnly = new(@"\A[0-9,-.]+\z", RegexOptions.CultureInvariant);
    private static readonly Regex Placeholder = new(@"\{[0-9,-.]+\}|\{n\}", RegexOptions.CultureInvariant);

    /// <summary>Parses a comma-separated list of ranges, or fails with <c>invalid format: VALUE</c>.</summary>
    public static IReadOnlyList<FzfFieldRange> ParseRanges(string value) =>
        TryParseRanges(value) ?? throw new FzfOptionsException($"invalid format: {value}");

    /// <summary>
    /// Parses <c>--with-nth</c> or <c>--accept-nth</c>. A value of field index characters only is a range list, never a
    /// template; any other value is a template, which needs a <c>{n}</c> or a placeholder of field index characters,
    /// valid as a range list or not.
    /// </summary>
    public static FzfFieldSelection ParseSelection(string value)
    {
        if (IndexCharactersOnly.IsMatch(value))
        {
            return new FzfFieldSelection(value, ParseRanges(value));
        }

        return Placeholder.IsMatch(value)
            ? new FzfFieldSelection(value, null)
            : throw new FzfOptionsException($"template should include at least 1 placeholder: {value}");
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
        return beginValid && endValid && !RunsFromEndToStart(first, last) ? new FzfFieldRange(first, last) : null;
    }

    // A range from a field counted from the end to one counted from the start, such as "-2..1", is invalid.
    private static bool RunsFromEndToStart(int? begin, int? end) => begin is < 0 && end is > 0;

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

    // fzf reads 64-bit indexes: one past int's range names a field no record has, as int's limit does.
    private static bool TryParseIndex(string text, out int index)
    {
        string digits = text.StartsWith('-') ? text[1..] : text;
        bool valid = long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
            && digits.All(char.IsAsciiDigit)
            && value != 0;
        index = (int)Math.Clamp(value, -int.MaxValue, int.MaxValue);
        return valid;
    }
}
