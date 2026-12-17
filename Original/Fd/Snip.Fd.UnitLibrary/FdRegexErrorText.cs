using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Fd;

/// <summary>
/// Writes fd 10.5.2's own text for a regular expression its regex crate refuses: the pattern, a caret
/// under the part at fault, the reason and fd's note on literal and glob searches. Built from the
/// <see cref="RegexParseException"/> .NET raises for the same pattern (ADR-0025).
/// </summary>
internal static class FdRegexErrorText
{
    /// <summary>fd's note after every regex parse error.</summary>
    internal const string Note = "Note: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.";

    /// <summary>
    /// fd's whole error text for <paramref name="pattern"/>, ending in a newline, or <see langword="null"/>
    /// when the error is one whose text is not yet mapped to fd's.
    /// </summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    /// <param name="exception">What .NET reported for it.</param>
    public static string? Describe(string pattern, RegexParseException exception)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(exception);
        if (pattern.Contains("(?P<", StringComparison.Ordinal))
        {
            // NamePattern rewrites (?P< to (?<, so .NET's offset does not point into the pattern as given.
            return null;
        }

        if (!Faults.TryGetValue(exception.Error, out Func<string, int, (string Reason, int Start, int Length)>? locate))
        {
            return null;
        }

        (string reason, int start, int length) = locate(pattern, exception.Offset);
        return Format(pattern, reason, start, length);
    }

    /// <summary>For each mapped .NET error kind: the regex crate's reason and the span its caret marks, from the pattern and .NET's offset.</summary>
    private static readonly Dictionary<RegexParseError, Func<string, int, (string Reason, int Start, int Length)>> Faults = new()
    {
        [RegexParseError.InsufficientClosingParentheses] = (pattern, _) => ("unclosed group", LastUnclosedGroup(pattern), 1),
        [RegexParseError.InsufficientOpeningParentheses] = (_, offset) => ("unopened group", offset - 1, 1),
        [RegexParseError.UnterminatedBracket] = (pattern, _) => ("unclosed character class", pattern.LastIndexOf('['), 1),
        [RegexParseError.QuantifierAfterNothing] = (_, offset) => ("repetition operator missing expression", offset - 1, 1),
        [RegexParseError.UnrecognizedEscape] = (_, offset) => ("unrecognized escape sequence", offset - 2, 2),
        [RegexParseError.ReversedQuantifierRange] = RepetitionRange,
    };

    private static (string Reason, int Start, int Length) RepetitionRange(string pattern, int offset)
    {
        int start = pattern.LastIndexOf('{', offset - 1);
        return ("invalid repetition count range, the start must be <= the end", start, offset - start);
    }

    /// <summary>The index of the innermost <c>(</c> still open at the end of <paramref name="pattern"/>, skipping escapes and character classes.</summary>
    /// <param name="pattern">A pattern with at least one unclosed group.</param>
    internal static int LastUnclosedGroup(string pattern)
    {
        Stack<int> open = new();
        int index = 0;
        while (index < pattern.Length)
        {
            index = Step(pattern, index, open);
        }

        return open.Peek();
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
            return SkipClass(pattern, index);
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

    private static int SkipClass(string pattern, int index)
    {
        // A ']' straight after '[' or '[^' is a literal member, not the end of the class.
        int scan = index + 1;
        scan += scan < pattern.Length && pattern[scan] == '^' ? 1 : 0;
        scan += scan < pattern.Length && pattern[scan] == ']' ? 1 : 0;
        int end = pattern.IndexOf(']', Math.Min(scan, pattern.Length));
        return end < 0 ? pattern.Length : end + 1;
    }

    private static string Format(string pattern, string reason, int start, int length)
    {
        StringBuilder text = new();
        text.Append("[fd error]: regex parse error:\n    ").Append(pattern).Append("\n    ")
            .Append(' ', start).Append('^', length)
            .Append("\nerror: ").Append(reason).Append("\n\n").Append(Note).Append('\n');
        return text.ToString();
    }
}
