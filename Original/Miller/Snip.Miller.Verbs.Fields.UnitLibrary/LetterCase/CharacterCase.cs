using System.Text;

namespace Snip.Miller.Verbs.Fields.LetterCase;

/// <summary>The upper, lower and title case of one character, the same on every machine.</summary>
internal static class CharacterCase
{
    private static readonly Rune CapitalIWithDot = new('\u0130');

    /// <summary>Gives the one character Go's <c>unicode.ToUpper</c> gives: <c>ß</c> stays.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Its simple upper case.</returns>
    public static Rune SimpleUpper(Rune character) => new(CaseRange.Map(SimpleCaseRanges.ToUpper, character.Value));

    /// <summary>Gives the one character Go's <c>unicode.ToLower</c> gives.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Its simple lower case.</returns>
    public static Rune SimpleLower(Rune character) => new(CaseRange.Map(SimpleCaseRanges.ToLower, character.Value));

    /// <summary>Gives the upper case, which can be several characters: <c>ß</c> gives <c>SS</c>.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Its full upper case.</returns>
    public static string Upper(Rune character) =>
        SpecialCaseMappings.All.TryGetValue(character.Value, out (string Upper, string Title) special) ? special.Upper : SimpleUpper(character).ToString();

    /// <summary>Gives the title case, which can be several characters: <c>ß</c> gives <c>Ss</c>.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Its full title case.</returns>
    public static string Title(Rune character) =>
        SpecialCaseMappings.All.TryGetValue(character.Value, out (string Upper, string Title) special) ? special.Title : SimpleUpper(character).ToString();

    /// <summary>Gives the lower case; <c>İ</c> alone gives two characters, an <c>i</c> and a dot above.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Its full lower case.</returns>
    public static string Lower(Rune character) => character == CapitalIWithDot ? "i\u0307" : SimpleLower(character).ToString();
}
