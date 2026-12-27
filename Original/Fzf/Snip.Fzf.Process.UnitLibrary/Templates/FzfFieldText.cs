using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Options;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// Splits text into fields and joins the fields a list of ranges picks, translated from
/// <c>awkTokenizer</c>, <c>Tokenize</c>, <c>Transform</c> and <c>JoinTokens</c> in fzf 0.76.0's
/// <c>src/tokenizer.go</c> (MIT). Each field keeps the delimiter that ends it.
/// </summary>
internal static class FzfFieldText
{
    /// <summary>The fields of <paramref name="text"/> that <paramref name="ranges"/> pick, joined in range order.</summary>
    /// <param name="text">The text.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The joined fields.</returns>
    internal static string Pick(string text, FzfPlaceholderDelimiter delimiter, IReadOnlyList<FzfFieldRange> ranges)
    {
        IReadOnlyList<string> fields = Split(text, delimiter);
        StringBuilder picked = new();
        foreach (FzfFieldRange range in ranges)
        {
            AppendRange(picked, fields, range);
        }

        return picked.ToString();
    }

    /// <summary>Removes the delimiter ending <paramref name="text"/>: the literal once, or the last match of the expression when it ends the text; nothing for AWK-style fields.</summary>
    /// <param name="text">The text.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <returns>The text without its last delimiter.</returns>
    internal static string StripLastDelimiter(string text, FzfPlaceholderDelimiter delimiter)
    {
        if (delimiter.Literal is string literal)
        {
            return text.EndsWith(literal, StringComparison.Ordinal) ? text[..^literal.Length] : text;
        }

        Match? last = delimiter.Pattern is Regex pattern ? FzfDelimiterMatches.FindAll(pattern, text).LastOrDefault() : null;
        return last is not null && last.Index + last.Length == text.Length ? text[..last.Index] : text;
    }

    /// <summary>Splits text into fields, each ending with its delimiter.</summary>
    /// <param name="text">The text.</param>
    /// <param name="delimiter">How fields are split.</param>
    /// <returns>The fields.</returns>
    internal static IReadOnlyList<string> Split(string text, FzfPlaceholderDelimiter delimiter)
    {
        if (delimiter.Literal is string literal)
        {
            return SplitAfter(text, literal);
        }

        return delimiter.Pattern is Regex pattern ? SplitAfterMatches(text, pattern) : SplitAwk(text);
    }

    private static void AppendRange(StringBuilder picked, IReadOnlyList<string> fields, FzfFieldRange range)
    {
        (long begin, long end) = Bounds(range, fields.Count);
        for (long index = Math.Max(1, begin); index <= Math.Min(fields.Count, end); index++)
        {
            picked.Append(fields[(int)(index - 1)]);
        }
    }

    // fzf's Transform: ".." is every field, a single index one field, an open end runs to the first or last.
    private static (long Begin, long End) Bounds(FzfFieldRange range, long count)
    {
        long begin = range.Begin == FzfFieldRange.Open ? 1 : FromEnd(range.Begin, count);
        if (range.Begin == range.End)
        {
            return range.Begin == FzfFieldRange.Open ? (1, count) : (begin, begin);
        }

        return (begin, range.End == FzfFieldRange.Open ? count : FromEnd(range.End, count));
    }

    private static long FromEnd(long index, long count) => index < 0 ? index + count + 1 : index;

    // Go's strings.SplitAfter: an empty separator splits after every character sequence.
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

    // fzf's awkTokenizer: blanks (tab, space, line feed) before the first field belong to none.
    private static List<string> SplitAwk(string text)
    {
        List<string> fields = [];
        int begin = -1;
        for (int index = 0; index < text.Length; index++)
        {
            if (StartsAwkField(text, index))
            {
                AddField(fields, text, begin, index);
                begin = index;
            }
        }

        AddField(fields, text, begin, text.Length);
        return fields;
    }

    private static void AddField(List<string> fields, string text, int begin, int end)
    {
        if (begin >= 0)
        {
            fields.Add(text[begin..end]);
        }
    }

    private static bool StartsAwkField(string text, int index) => !IsAwkBlank(text[index]) && (index == 0 || IsAwkBlank(text[index - 1]));

    private static bool IsAwkBlank(char character) => character is '\t' or ' ' or '\n';
}
