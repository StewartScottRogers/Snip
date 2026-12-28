using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression for text that holds bytes that are not UTF-8, so that nothing in it matches the characters that stand for them
/// (<see cref="SearchedText"/>, <see cref="StrayContinuationBytes"/>). As in ripgrep, <c>\B</c> and the half word boundaries of <c>-w</c> do not
/// match beside such bytes either, unless a stray byte is read past to the character before it.
/// </summary>
internal static class InvalidTextRewriter
{
    private const string Invalid = "\\uFFFF";

    private const string Strays = "\\uFDD0\\uFDD1";

    /// <summary>What can match more than one character, and <c>\uFFFF</c> itself.</summary>
    private static readonly Regex Class = new(@"^(?:\[|\\[WDSpP]|\\uFFFF)", RegexOptions.CultureInvariant);

    /// <summary>Rewrites an expression.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="isDotAll">Whether <c>.</c> matches a line feed at its start.</param>
    /// <param name="hasStrays">Whether the text has marked stray bytes.</param>
    public static string Rewrite(string expression, bool isDotAll, bool hasStrays = false)
    {
        PatternToken[] tokens = [.. PatternAtomReader.ReadTokens(expression, isDotAll)];
        string broken = hasStrays ? Invalid + Strays : Invalid;
        StringBuilder output = new();
        for (int index = 0; index < tokens.Length; index++)
        {
            string before = index > 0 ? tokens[index - 1].Text : string.Empty;
            string text = tokens[index].Text;
            string? boundary = RewriteBoundary(before, text, IsBeforeWordStart(tokens, index), broken);
            output.Append(boundary ?? (tokens[index].Atom is PatternAtom atom ? RewriteAtom(atom, broken) : text));
        }

        return output.ToString();
    }

    // As \< is written where its word characters are spelled out: a look back that is followed by a look ahead for a word.
    private static bool IsBeforeWordStart(PatternToken[] tokens, int index) => index + 2 < tokens.Length && tokens[index + 2].Text == "(?=";

    /// <summary>The part of a boundary that sees invalid bytes otherwise; null for anything else.</summary>
    private static string? RewriteBoundary(string before, string text, bool isWordStart, string broken)
    {
        if (text == "\\B")
        {
            return RewriteNonBoundary(broken);
        }

        // A class that starts with \w has what stands for letters past U+FFFF too.
        return text == "\\w" ? RewriteWordInLookAround(before, text, isWordStart, broken)
            : text.StartsWith("[\\w", StringComparison.Ordinal) ? RewriteWordInLookAround(before, text[1..^1], isWordStart, broken)
            : null;
    }

    // Before the place only a byte that no boundary reads past; behind it any broken byte.
    private static string RewriteNonBoundary(string broken)
    {
        string behind = broken.Length > Invalid.Length ? $"[{broken}]" : broken;
        return $"(?:(?<!{Invalid})\\B(?!{behind}))";
    }

    // The word of a look-around: what ends a word behind a place has the stray bytes that do, and what starts none after it has every broken byte.
    private static string? RewriteWordInLookAround(string before, string word, bool isWordStart, string broken)
    {
        string strays = broken.Length > Invalid.Length ? "\\uFDD0" : string.Empty;
        return before == "(?!" ? $"[{word}{broken}]" : RewriteWordInLookBehind(before, word + strays, isWordStart, strays.Length > 0);
    }

    private static string? RewriteWordInLookBehind(string before, string word, bool isWordStart, bool hasStrays)
    {
        if (before == "(?<!")
        {
            string unread = isWordStart ? string.Empty : Invalid;
            return $"[{word}{unread}]";
        }

        return before == "(?<=" && hasStrays ? $"[{word}]" : null;
    }

    private static string RewriteAtom(PatternAtom atom, string broken)
    {
        if (atom.Text == ".")
        {
            return atom.IsDotAll ? $"[^{broken}]" : $"[^\\n{broken}]";
        }

        return Class.IsMatch(atom.Text) && atom.MatchesOneOf("\uFFFF\uFDD0\uFDD1") ? ClassSubtraction.LeaveOut(atom.Text, broken) : atom.Text;
    }
}
