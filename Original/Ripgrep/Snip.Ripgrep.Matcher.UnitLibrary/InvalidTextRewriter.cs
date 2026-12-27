using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression for text that holds bytes that are not UTF-8, so that nothing in it matches the character that stands for them
/// (<see cref="SearchedText"/>). As in ripgrep, <c>\B</c> and the half word boundaries of <c>-w</c> do not match beside such bytes either.
/// </summary>
internal static class InvalidTextRewriter
{
    private const string Invalid = "\\uFFFF";

    /// <summary>What can match more than one character, and <c>\uFFFF</c> itself.</summary>
    private static readonly Regex Class = new(@"^(?:\[|\\[WDSpP]|\\uFFFF)", RegexOptions.CultureInvariant);

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    public static string Rewrite(string expression, bool isDotAll)
    {
        StringBuilder output = new();
        string before = string.Empty;
        foreach (PatternToken token in PatternAtomReader.ReadTokens(expression, isDotAll))
        {
            output.Append(RewriteBoundary(before, token.Text) ?? (token.Atom is PatternAtom atom ? RewriteAtom(atom) : token.Text));
            before = token.Text;
        }

        return output.ToString();
    }

    /// <summary>The part of a boundary that is false beside invalid bytes; null for anything else.</summary>
    private static string? RewriteBoundary(string before, string text) => (before, text) switch
    {
        ("(?!" or "(?<!", "\\w") => $"[\\w{Invalid}]",

        // With what stands for letters past U+FFFF.
        ("(?!" or "(?<!", _) when text.StartsWith("[\\w", StringComparison.Ordinal) => $"{text[..^1]}{Invalid}]",
        (_, "\\B") => $"(?:(?<!{Invalid})\\B(?!{Invalid}))",
        _ => null,
    };

    private static string RewriteAtom(PatternAtom atom)
    {
        if (atom.Text == ".")
        {
            return atom.IsDotAll ? $"[^{Invalid}]" : $"[^\\n{Invalid}]";
        }

        return Class.IsMatch(atom.Text) && atom.MatchesOneOf(SearchedText.InvalidBytes.ToString()) ? ClassSubtraction.LeaveOut(atom.Text, Invalid) : atom.Text;
    }
}
