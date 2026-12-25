using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// Rewrites an expression for .NET's engine that backtracks, which in .NET 10 does not give back a character of some repetitions before a boundary and
/// so finds nothing with <c>[^a-z]+\b-</c> in <c>12-</c> (ADR-0441). That happens to a negated class of nothing but word characters before <c>\b</c>, and to
/// <c>\W</c>, <c>\D</c> and a single character outside words before <c>\B</c>. Written as all characters without some, they match the same and are not taken for these.
/// </summary>
internal static class BoundaryRepetitionRewriter
{
    /// <summary>A negated class of characters and ranges, none of them an ASCII character outside words.</summary>
    private static readonly Regex NotWordCharacters = new(
        @"^\[\^(?<left>(?:-?(?:[0-9A-Za-z_\u0080-\uFFFF]|\\u(?!00(?:[0-2][0-9A-F]|3[A-F]|40|5[B-E]|60|7[B-F]))[0-9A-F]{4}))+)\]$", RegexOptions.CultureInvariant);

    /// <summary>What .NET reads as <c>\W</c>.</summary>
    private static readonly Regex NotWord = new(@"^(?:\[?\\W\]?|\[\^\\w\])$", RegexOptions.CultureInvariant);

    /// <summary>What .NET reads as <c>\D</c>.</summary>
    private static readonly Regex NotDigit = new(@"^(?:\[?\\(?:D|P\{Nd\})\]?|\[\^\\(?:d|p\{Nd\})\])$", RegexOptions.CultureInvariant);

    /// <summary>One character, itself, escaped or alone in a class, that is not an ASCII one of words.</summary>
    private static readonly Regex OtherCharacter = new(
        @"^(?<open>\[)?(?<one>(?(open)[^\w\\^]|[^\w\\\[.^$])|\\(?:\W|[aefnrtv]|u(?!00(?:3[0-9]|[46][1-9A-F]|[57][0-9A]|5F))[0-9A-F]{4}))(?:-?\k<one>)*(?(open)\])$", RegexOptions.CultureInvariant);

    /// <summary>Rewrites an expression; one without a boundary, or without such a class, stays as it is.</summary>
    /// <param name="expression">A valid .NET expression.</param>
    /// <param name="options">Its options.</param>
    public static string Rewrite(string expression, RegexOptions options)
    {
        if (!expression.Contains("\\b", StringComparison.OrdinalIgnoreCase))
        {
            return expression;
        }

        List<PatternToken> tokens = [.. PatternAtomReader.ReadTokens(expression, options)];
        bool hasBoundary = Has(tokens, "\\b");
        bool hasOpposite = Has(tokens, "\\B");
        return string.Concat(tokens.Select((token, index) => IsRepeated(tokens, index) ? Rewrite(token.Text, hasBoundary, hasOpposite) : token.Text));
    }

    private static bool Has(List<PatternToken> tokens, string atom) => tokens.Exists(token => token.Atom?.Text == atom);

    /// <summary>
    /// Whether a piece is an atom that may be repeated: what follows it is no atom, but a repetition, the end of a group or, as in <c>(?:-|)-</c>, which .NET reads as
    /// <c>-{1,2}</c>, of an alternative.
    /// </summary>
    private static bool IsRepeated(List<PatternToken> tokens, int index) =>
        tokens[index].Atom is not null && index + 1 < tokens.Count && tokens[index + 1].Atom is null;

    private static string Rewrite(string atom, bool hasBoundary, bool hasOpposite)
    {
        string rewritten = hasBoundary ? NotWordCharacters.Replace(atom, @"[\s\S-[${left}]]") : atom;
        return hasOpposite ? RewriteBeforeOpposite(rewritten) : rewritten;
    }

    private static string RewriteBeforeOpposite(string atom)
    {
        string rewritten = NotDigit.Replace(NotWord.Replace(atom, @"[\s\S-[\w]]"), @"[\s\S-[\d]]");
        return OtherCharacter.Replace(rewritten, @"[\s\S-[^${one}]]");
    }
}
