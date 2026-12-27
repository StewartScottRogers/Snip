using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

/// <summary>Splits a candidate into fields and picks the <c>--nth</c> ones, as fzf 0.76.0's <c>Tokenize</c>, <c>Transform</c> and <c>StripLastDelimiter</c>.</summary>
internal static class FzfFieldTokenizer
{
    /// <summary>The fields a term matches: one per range, the last with its trailing delimiter removed unless fields are split AWK-style.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <param name="ranges">The <c>--nth</c> ranges.</param>
    /// <returns>One field per range.</returns>
    public static IReadOnlyList<FzfFieldToken> SelectFields(string candidate, FzfFieldDelimiter delimiter, IReadOnlyList<FzfFieldRange> ranges)
    {
        IReadOnlyList<FzfFieldToken> tokens = Tokenize(candidate, delimiter);
        List<FzfFieldToken> selected = [.. ranges.Select(range => Transform(tokens, range))];
        if (selected.Count > 0 && !delimiter.IsAwk)
        {
            FzfFieldToken last = selected[^1];
            selected[^1] = last with { Text = StripLastDelimiter(last.Text, delimiter) };
        }

        return selected;
    }

    /// <summary>Splits a candidate into fields, each ending with its delimiter.</summary>
    /// <param name="text">The candidate.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <returns>The fields, with the runes before each.</returns>
    public static IReadOnlyList<FzfFieldToken> Tokenize(string text, FzfFieldDelimiter delimiter)
    {
        if (delimiter.Literal is not null)
        {
            return WithPrefixLengths(SplitAfter(text, delimiter.Literal), 0);
        }

        if (delimiter.Pattern is not null)
        {
            return WithPrefixLengths(SplitAfterMatches(text, delimiter.Pattern), 0);
        }

        (List<string> tokens, int leadingBlanks) = SplitAwk(text);
        return WithPrefixLengths(tokens, leadingBlanks);
    }

    /// <summary>Removes the delimiter that ends a field: the literal once, the last match of the expression when it ends the text, or trailing white space AWK-style.</summary>
    /// <param name="text">The field's text.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <returns>The text without its delimiter.</returns>
    public static string StripLastDelimiter(string text, FzfFieldDelimiter delimiter)
    {
        if (delimiter.Literal is not null)
        {
            return StripLiteral(text, delimiter.Literal);
        }

        return delimiter.Pattern is not null ? StripPattern(text, delimiter.Pattern) : text.TrimEnd();
    }

    private static string StripLiteral(string text, string literal) =>
        literal.Length > 0 && text.EndsWith(literal, StringComparison.Ordinal) ? text[..^literal.Length] : text;

    private static string StripPattern(string text, Regex pattern)
    {
        Match? last = FzfDelimiterMatches.FindAll(pattern, text).LastOrDefault();
        return last is not null && last.Index + last.Length == text.Length ? text[..last.Index] : text;
    }

    internal static FzfFieldToken Transform(IReadOnlyList<FzfFieldToken> tokens, FzfFieldRange range)
    {
        int count = tokens.Count;
        int begin = FromEnd(range.Begin ?? 1, count);
        int end = FromEnd(range.End ?? count, count);
        int minIndex = IsSingleIndex(range) ? SingleIndexMinimum(begin, count) : Math.Max(0, begin - 1);
        return new FzfFieldToken(MergeFields(tokens, begin, end), minIndex < count ? tokens[minIndex].PrefixLength : 0);
    }

    private static bool IsSingleIndex(FzfFieldRange range) => range.Begin is not null && range.Begin == range.End;

    private static int SingleIndexMinimum(int index, int count) => index >= 1 && index <= count ? index - 1 : 0;

    private static string MergeFields(IReadOnlyList<FzfFieldToken> tokens, int begin, int end)
    {
        StringBuilder merged = new();
        for (int index = Math.Max(1, begin); index <= Math.Min(tokens.Count, end); index++)
        {
            merged.Append(tokens[index - 1].Text);
        }

        return merged.ToString();
    }

    private static int FromEnd(int index, int count) => index < 0 ? index + count + 1 : index;

    private static List<FzfFieldToken> WithPrefixLengths(List<string> tokens, int begin)
    {
        List<FzfFieldToken> result = [];
        int prefixLength = begin;
        foreach (string token in tokens)
        {
            result.Add(new FzfFieldToken(token, prefixLength));
            prefixLength += token.EnumerateRunes().Count();
        }

        return result;
    }

    // Go's strings.SplitAfter: an empty separator splits after every rune.
    private static List<string> SplitAfter(string text, string separator)
    {
        if (separator.Length == 0)
        {
            return [.. text.EnumerateRunes().Select(rune => rune.ToString())];
        }

        List<string> parts = [];
        int start = 0;
        for (int index = text.IndexOf(separator, StringComparison.Ordinal); index >= 0; index = text.IndexOf(separator, start, StringComparison.Ordinal))
        {
            parts.Add(text[start..(index + separator.Length)]);
            start = index + separator.Length;
        }

        parts.Add(text[start..]);
        return parts;
    }

    private static List<string> SplitAfterMatches(string text, Regex pattern)
    {
        List<string> parts = [];
        int begin = 0;
        foreach (Match match in FzfDelimiterMatches.FindAll(pattern, text))
        {
            int end = match.Index + match.Length;
            parts.Add(text[begin..end]);
            begin = end;
        }

        if (begin < text.Length)
        {
            parts.Add(text[begin..]);
        }

        return parts;
    }

    // fzf's awkTokenizer: a field is a run of non-blanks and the blanks (tab, space, line feed) after it.
    private static (List<string> Tokens, int LeadingBlanks) SplitAwk(string text)
    {
        List<string> tokens = [];
        int leadingBlanks = CountLeadingBlanks(text);
        int begin = leadingBlanks;
        for (int index = leadingBlanks + 1; index < text.Length; index++)
        {
            if (StartsField(text, index))
            {
                tokens.Add(text[begin..index]);
                begin = index;
            }
        }

        if (begin < text.Length)
        {
            tokens.Add(text[begin..]);
        }

        return (tokens, leadingBlanks);
    }

    private static int CountLeadingBlanks(string text)
    {
        int count = 0;
        while (count < text.Length && IsAwkBlank(text[count]))
        {
            count++;
        }

        return count;
    }

    private static bool StartsField(string text, int index) => IsAwkBlank(text[index - 1]) && !IsAwkBlank(text[index]);

    private static bool IsAwkBlank(char character) => character is '\t' or ' ' or '\n';
}
