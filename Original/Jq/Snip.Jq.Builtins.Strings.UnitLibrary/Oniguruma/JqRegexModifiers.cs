using System.Text.RegularExpressions;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// The modifier string of jq's regex builtins, as <c>f_match</c> reads it: <c>g</c> every match, <c>i</c> ignore
/// case, <c>x</c> extended syntax, <c>m</c> (Oniguruma's MULTILINE) dot matches newline, <c>s</c> (Oniguruma's
/// SINGLELINE, which Perl syntax already has) nothing more, <c>p</c> both m and s, <c>l</c> longest match and
/// <c>n</c> no empty match.
/// </summary>
/// <param name="Global">Whether every match is wanted (<c>g</c>).</param>
/// <param name="Longest">Whether the longest match is wanted (<c>l</c>).</param>
/// <param name="NotEmpty">Whether empty matches are ignored (<c>n</c>).</param>
/// <param name="Extended">Whether white space and <c>#</c> comments in the pattern are ignored (<c>x</c>).</param>
/// <param name="Options">The .NET options the rest come to.</param>
internal sealed record JqRegexModifiers(bool Global, bool Longest, bool NotEmpty, bool Extended, RegexOptions Options)
{
    private static readonly JqRegexModifiers None = new(false, false, false, false, RegexOptions.CultureInvariant);

    private static readonly Dictionary<char, Func<JqRegexModifiers, JqRegexModifiers>> Letters = new()
    {
        ['g'] = modifiers => modifiers with { Global = true },
        ['i'] = modifiers => modifiers with { Options = modifiers.Options | RegexOptions.IgnoreCase },
        ['x'] = modifiers => modifiers with { Extended = true },
        ['m'] = modifiers => modifiers with { Options = modifiers.Options | RegexOptions.Singleline },
        ['s'] = modifiers => modifiers,
        ['p'] = modifiers => modifiers with { Options = modifiers.Options | RegexOptions.Singleline },
        ['l'] = modifiers => modifiers with { Longest = true },
        ['n'] = modifiers => modifiers with { NotEmpty = true },
    };

    /// <summary>Reads a modifier value: a string of modifier letters, or null for none.</summary>
    /// <param name="modifiers">The value.</param>
    /// <returns>The modifiers.</returns>
    /// <exception cref="JqError">The value is not a string or null, or holds a letter that is not a modifier.</exception>
    public static JqRegexModifiers Parse(JqValue modifiers) => modifiers switch
    {
        JqNull => None,
        JqString letters => letters.Value.EnumerateRunes().Aggregate(None, (parsed, letter) => Apply(parsed, letter, letters.Value)),
        _ => throw JqTypeErrorText.For(modifiers, "is not a string"),
    };

    private static JqRegexModifiers Apply(JqRegexModifiers parsed, System.Text.Rune letter, string letters)
    {
        return letter.IsBmp && Letters.TryGetValue((char)letter.Value, out Func<JqRegexModifiers, JqRegexModifiers>? apply)
            ? apply(parsed)
            : throw new JqError($"{letters} is not a valid modifier string");
    }
}
