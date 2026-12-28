using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites a .NET expression for text with <see cref="OtherWordCharacters"/>, so that <c>\w</c>, <c>\W</c>, <c>\b</c> and <c>\B</c> take them for part
/// of a word as ripgrep does. A boundary becomes a look-around, which .NET's linear engine refuses.
/// </summary>
internal static class WordRewriter
{
    private static readonly string[] Asking = ["\\w", "\\W", "\\b", "\\B"];

    /// <summary>Whether an expression must be rewritten for such text. An escaped backslash before one of the letters is taken for asking too.</summary>
    /// <param name="expression">A .NET expression.</param>
    public static bool Concerns(string expression) => Array.Exists(Asking, escape => expression.Contains(escape, StringComparison.Ordinal));

    /// <summary>Whether an expression has a boundary.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    public static bool HasBoundary(string expression, RegexOptions options) =>
        PatternAtomReader.ReadTokens(expression, options).Any(token => token.Atom?.Text is "\\b" or "\\B");

    /// <summary>Rewrites <c>\w</c> and <c>\W</c>, also in classes. This comes before case is folded, for which it must be known what a class holds.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    public static string RewriteClasses(string expression, RegexOptions options) => Rewrite(expression, options, RustWordCharacters.Extend);

    /// <summary>Rewrites <c>\b</c> and <c>\B</c>. This comes last, since other rewriters take a look-around for the half boundary of <c>-w</c>.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    /// <param name="word">What it matches a word character with, when that is not <c>\w</c>.</param>
    /// <param name="hasStrays">Whether the text has marked stray bytes (<see cref="StrayContinuationBytes"/>), one of which may end a word.</param>
    public static string RewriteBoundaries(string expression, RegexOptions options, string? word, bool hasStrays)
    {
        string extended = RustWordCharacters.Extend(word ?? "\\w");
        string before = hasStrays ? $"(?:{extended}|{StrayContinuationBytes.AfterWord})" : extended;
        return Rewrite(expression, options, atom => atom switch
        {
            "\\b" => $"(?:(?<={before})(?!{extended})|(?<!{before})(?={extended}))",
            "\\B" => $"(?:(?<={before})(?={extended})|(?<!{before})(?!{extended}))",
            _ => atom,
        });
    }

    private static string Rewrite(string expression, RegexOptions options, Func<string, string> rewriteAtom)
    {
        StringBuilder output = new();
        foreach (PatternToken token in PatternAtomReader.ReadTokens(expression, options))
        {
            output.Append(token.Atom is PatternAtom atom ? rewriteAtom(atom.Text) : token.Text);
        }

        return output.ToString();
    }
}
