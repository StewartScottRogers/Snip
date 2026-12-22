using System.Text.RegularExpressions;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The checks of run-time <c>--nth</c> and <c>--with-nth</c> values, translated from <c>splitNth</c>,
/// <c>nthTransformer</c> and <c>RangesToString</c> in fzf 0.76.0 (<c>src/options.go</c>, <c>src/tokenizer.go</c>, MIT).
/// </summary>
internal static class FzfNthExpression
{
    private static readonly Regex RangeListPattern = new(@"^[0-9,\-.]+\z", RegexOptions.CultureInvariant);

    private static readonly Regex PlaceholderPattern = new(@"\{[0-9,\-.]+\}|\{n\}", RegexOptions.CultureInvariant);

    /// <summary>The ranges of a <c>--nth</c> value; none for an empty one, <see langword="null"/> for an invalid one.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The ranges.</returns>
    public static IReadOnlyList<FzfFieldRange>? Ranges(string value)
    {
        if (value.Length == 0)
        {
            return [];
        }

        return RangeListPattern.IsMatch(value) ? FzfFieldRange.ParseList(value) : null;
    }

    /// <summary>Whether two range lists search the same fields: equal lists, or both every field (no range, or <c>..</c> alone).</summary>
    /// <param name="first">One list.</param>
    /// <param name="second">The other.</param>
    /// <returns>True when they do.</returns>
    public static bool SearchSameFields(IReadOnlyList<FzfFieldRange> first, IReadOnlyList<FzfFieldRange> second) =>
        first.SequenceEqual(second) || (IsEveryField(first) && IsEveryField(second));

    /// <summary>The ranges as fzf prints them in <c>FZF_NTH</c>.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The text.</returns>
    public static string TextOf(IReadOnlyList<FzfFieldRange> ranges) => string.Join(',', ranges.Select(TextOf));

    /// <summary>Whether fzf accepts <paramref name="value"/> for <c>--with-nth</c>: a range list, or a template with a placeholder.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when it does.</returns>
    public static bool IsTemplate(string value) =>
        RangeListPattern.IsMatch(value) ? FzfFieldRange.ParseList(value) is not null : PlaceholderPattern.IsMatch(value);

    private static bool IsEveryField(IReadOnlyList<FzfFieldRange> ranges) => ranges.Count == 0 || (ranges.Count == 1 && IsFull(ranges[0]));

    private static bool IsFull(FzfFieldRange range) => range is { Begin: FzfFieldRange.Open, End: FzfFieldRange.Open };

    private static string TextOf(FzfFieldRange range)
    {
        if (range.Begin == range.End && !IsFull(range))
        {
            return $"{range.Begin}";
        }

        string begin = range.Begin == FzfFieldRange.Open ? string.Empty : $"{range.Begin}";
        string end = range.End == FzfFieldRange.Open ? string.Empty : $"{range.End}";
        return range.Begin == -1 ? begin : $"{begin}..{end}";
    }
}
