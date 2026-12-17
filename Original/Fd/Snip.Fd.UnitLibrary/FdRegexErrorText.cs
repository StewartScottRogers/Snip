using System.Text;
using System.Text.RegularExpressions;
using Snip.RustRegex;

namespace Snip.Fd;

/// <summary>
/// Writes fd 10.5.2's own text for a regular expression its regex crate refuses: the pattern, a caret
/// under the part at fault, the reason and fd's note on literal and glob searches. Built from the
/// <see cref="RegexParseException"/> .NET raises for the same pattern, located by
/// <see cref="RegexFaultLocator"/>, or from the pattern itself when .NET's NonBacktracking engine refuses
/// a construct the regex crate also refuses (ADR-0026, ADR-0029).
/// </summary>
internal static class FdRegexErrorText
{
    /// <summary>fd's note after every regex parse error.</summary>
    internal const string Note = "Note: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.";

    /// <summary>
    /// fd's whole error text for <paramref name="pattern"/>, ending in a newline, or <see langword="null"/>
    /// when the error is one whose text is not mapped to fd's.
    /// </summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    /// <param name="error">What .NET reported for the pattern's translation.</param>
    /// <param name="patternOffset">.NET's offset, mapped back into the pattern as given.</param>
    public static string? Describe(string pattern, RegexParseError error, int patternOffset) =>
        RegexFaultLocator.Locate(pattern, error, patternOffset) is { } fault
            ? Format(pattern, new string(' ', fault.Start) + new string('^', fault.Length), fault.Reason)
            : null;

    /// <summary>fd's whole error text for a <paramref name="pattern"/> the regex crate refuses, as the translation found it.</summary>
    /// <param name="pattern">The pattern as given on the command line.</param>
    /// <param name="exception">The regex crate's reason and the spans its carets mark.</param>
    public static string Describe(string pattern, RegexSyntaxException exception)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(exception);
        StringBuilder carets = new();
        foreach (Range span in exception.Spans)
        {
            (int start, int length) = span.GetOffsetAndLength(int.MaxValue);
            carets.Append(' ', start - carets.Length).Append('^', length);
        }

        return Format(pattern, carets.ToString(), exception.Reason);
    }

    /// <summary>The index of the innermost <c>(</c> still open at the end of <paramref name="pattern"/>, skipping escapes and character classes.</summary>
    /// <param name="pattern">A pattern with at least one unclosed group.</param>
    internal static int LastUnclosedGroup(string pattern) => RegexFaultLocator.LastUnclosedGroup(pattern);

    private static string Format(string pattern, string carets, string reason)
    {
        StringBuilder text = new();
        text.Append("[fd error]: regex parse error:\n    ").Append(pattern).Append("\n    ").Append(carets)
            .Append("\nerror: ").Append(reason).Append("\n\n").Append(Note).Append('\n');
        return text.ToString();
    }
}
