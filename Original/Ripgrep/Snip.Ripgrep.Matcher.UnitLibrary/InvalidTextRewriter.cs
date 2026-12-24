using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression for text that holds bytes that are not UTF-8, so that nothing in it matches the character that stands for them
/// (<see cref="SearchedText"/>). As in ripgrep, <c>\B</c> and the half word boundaries of <c>-w</c> do not match beside such bytes either,
/// but with PCRE2 they do.
/// </summary>
internal static class InvalidTextRewriter
{
    private const string Invalid = "\\uFFFF";

    /// <summary>What can match more than one character, and <c>\uFFFF</c> itself.</summary>
    private static readonly Regex Class = new(@"^(?:\[|\\[WDSpP]|\\uFFFF)", RegexOptions.CultureInvariant);

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    /// <param name="isPcre2">Whether it was written for <c>-P</c>.</param>
    public static string Rewrite(string expression, bool isDotAll, bool isPcre2)
    {
        StringBuilder output = new();
        string before = string.Empty;
        foreach (PatternToken token in PatternAtomReader.ReadTokens(expression, isDotAll))
        {
            output.Append((isPcre2 ? null : RewriteBoundary(before, token.Text)) ?? (token.Atom is PatternAtom atom ? RewriteAtom(atom) : token.Text));
            before = token.Text;
        }

        return output.ToString();
    }

    /// <summary>The part of a boundary that is false beside invalid bytes; null for anything else.</summary>
    private static string? RewriteBoundary(string before, string text) => (before, text) switch
    {
        ("(?!" or "(?<!", "\\w") => $"[\\w{Invalid}]",
        (_, "\\B") => $"(?:(?<!{Invalid})\\B(?!{Invalid}))",
        _ => null,
    };

    private static string RewriteAtom(PatternAtom atom)
    {
        if (atom.Text == ".")
        {
            return atom.IsDotAll ? $"[^{Invalid}]" : $"[^\\n{Invalid}]";
        }

        return Class.IsMatch(atom.Text) && atom.MatchesOneOf(SearchedText.InvalidBytes.ToString()) ? LeaveOut(atom.Text) : atom.Text;
    }

    private static string LeaveOut(string text)
    {
        if (text[0] != '[')
        {
            return $"[{text}-[{Invalid}]]";
        }

        // A class can only leave out one other class.
        return text.EndsWith("]]", StringComparison.Ordinal) ? $"(?:(?!{Invalid}){text})" : $"{text[..^1]}-[{Invalid}]]";
    }
}
