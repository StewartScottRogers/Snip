using System.Text;
using System.Text.RegularExpressions;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// ripgrep 16.0.0's text for patterns its regex crate refuses: <c>rg: regex parse error:</c>, the joined
/// pattern, a caret under the part at fault and the reason. The joined pattern wraps each pattern as
/// <c>(?:...)</c> and joins them with <c>|</c>, as ripgrep shows it.
/// </summary>
internal static class RegexErrorText
{
    /// <summary>For each mapped .NET error kind: the regex crate's reason and where its caret goes, from the joined pattern and .NET's offset mapped into it.</summary>
    private static readonly Dictionary<RegexParseError, Func<string, int, (string Reason, int Start)>> Faults = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = (joined, _) => ("unclosed group", LastUnclosedGroup(joined)),
        [RegexParseError.InsufficientOpeningParentheses] = (_, offset) => ("unopened group", offset - 1),
        [RegexParseError.UnterminatedBracket] = (joined, _) => ("unclosed character class", joined.LastIndexOf('[')),
        [RegexParseError.QuantifierAfterNothing] = (_, offset) => ("repetition operator missing expression", offset - 1),
    };

    /// <summary>The text for a refusal the translation found, with the regex crate's own reason and spans.</summary>
    public static string Describe(string joined, RegexSyntaxException exception)
    {
        StringBuilder carets = new();
        foreach (Range span in exception.Spans)
        {
            (int start, int length) = span.GetOffsetAndLength(int.MaxValue);
            carets.Append(' ', start - carets.Length).Append('^', length);
        }

        return Format(joined, carets.ToString(), exception.Reason);
    }

    /// <summary>
    /// The text for a pattern .NET refuses: the regex crate's reason for the error kinds mapped, else .NET's
    /// own message without a caret line.
    /// </summary>
    /// <param name="joined">The joined pattern.</param>
    /// <param name="error">What .NET reported.</param>
    /// <param name="patternOffset">.NET's offset, mapped back into <paramref name="joined"/>.</param>
    /// <param name="message">.NET's message, used when the error kind is not mapped.</param>
    public static string Describe(string joined, RegexParseError error, int patternOffset, string message)
    {
        if (!Faults.TryGetValue(error, out Func<string, int, (string Reason, int Start)>? locate))
        {
            return $"rg: regex parse error:\n    {joined}\nerror: {message}\n";
        }

        (string reason, int start) = locate(joined, patternOffset);
        return Format(joined, new string(' ', start) + "^", reason);
    }

    /// <summary>The index of the innermost <c>(</c> still open at the end of <paramref name="pattern"/>, skipping escapes and character classes.</summary>
    internal static int LastUnclosedGroup(string pattern)
    {
        Stack<int> open = new();
        int index = 0;
        while (index < pattern.Length)
        {
            index = Step(pattern, index, open);
        }

        return open.Count > 0 ? open.Peek() : 0;
    }

    private static int Step(string pattern, int index, Stack<int> open)
    {
        char current = pattern[index];
        if (current == '\\')
        {
            return index + 2;
        }

        if (current == '[')
        {
            int end = pattern.IndexOf(']', Math.Min(index + 2, pattern.Length));
            return end < 0 ? pattern.Length : end + 1;
        }

        TrackGroup(current, index, open);
        return index + 1;
    }

    private static void TrackGroup(char current, int index, Stack<int> open)
    {
        if (current == '(')
        {
            open.Push(index);
        }
        else if (current == ')' && open.Count > 0)
        {
            open.Pop();
        }
    }

    private static string Format(string joined, string carets, string reason) =>
        $"rg: regex parse error:\n    {joined}\n    {carets}\nerror: {reason}\n";
}
