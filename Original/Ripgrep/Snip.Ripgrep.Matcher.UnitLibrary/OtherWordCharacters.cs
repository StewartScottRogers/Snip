using System.Buffers;
using System.Globalization;
using System.Text;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// The characters that ripgrep takes for part of a word and .NET does not: all those past U+FFFF, and up to it some marks, letter numbers and circled letters.
/// Every text is asked for them, so they are told without the tables of <see cref="RustRegex.Structure.UnicodeSets"/>, which take time to make.
/// </summary>
internal static class OtherWordCharacters
{
    /// <summary>The first of them, before which are the letters of most text.</summary>
    private const char First = '\u0488';

    private static readonly HashSet<UnicodeCategory> OtherCategories = [UnicodeCategory.SpacingCombiningMark, UnicodeCategory.EnclosingMark, UnicodeCategory.LetterNumber];

    private static readonly HashSet<UnicodeCategory> WordCategories =
    [
        .. OtherCategories,
        UnicodeCategory.UppercaseLetter,
        UnicodeCategory.LowercaseLetter,
        UnicodeCategory.TitlecaseLetter,
        UnicodeCategory.ModifierLetter,
        UnicodeCategory.OtherLetter,
        UnicodeCategory.NonSpacingMark,
        UnicodeCategory.DecimalDigitNumber,
    ];

    /// <summary>The two joiners, and letters in circles and squares.</summary>
    private static readonly (int First, int Last)[] OtherRanges = [(0x200C, 0x200D), (0x24B6, 0x24E9), (0x1F130, 0x1F149), (0x1F150, 0x1F169), (0x1F170, 0x1F189)];

    private static readonly Lazy<SearchValues<char>> Basic = new(() => SearchValues.Create(
        [.. Enumerable.Range(First, char.MaxValue + 1 - First).Where(codePoint => IsIn(OtherCategories, codePoint)).Select(codePoint => (char)codePoint)]));

    /// <summary>Looks through a text, once when it holds none but letters of most text.</summary>
    /// <param name="text">The text.</param>
    public static SpecialCharacters LookIn(ReadOnlySpan<char> text)
    {
        int start = text.IndexOfAnyInRange(First, char.MaxValue);
        return start < 0 ? SpecialCharacters.None : LookInRest(text[start..]);
    }

    private static SpecialCharacters LookInRest(ReadOnlySpan<char> text) =>
        (text.ContainsAnyInRange('\uD800', '\uDFFF') ? SpecialCharacters.Supplementary : SpecialCharacters.None)
        | (text.ContainsAny(Basic.Value) || HasSupplementary(text) ? SpecialCharacters.OtherWord : SpecialCharacters.None);

    private static bool HasSupplementary(ReadOnlySpan<char> text)
    {
        for (int next = text.IndexOfAnyInRange('\uD800', '\uDFFF'); next >= 0; next = text.IndexOfAnyInRange('\uD800', '\uDFFF'))
        {
            Rune.DecodeFromUtf16(text[next..], out Rune character, out int length);
            if (!character.IsBmp && IsIn(WordCategories, character.Value))
            {
                return true;
            }

            text = text[(next + length)..];
        }

        return false;
    }

    private static bool IsIn(HashSet<UnicodeCategory> categories, int codePoint) =>
        categories.Contains(CharUnicodeInfo.GetUnicodeCategory(codePoint)) || Array.Exists(OtherRanges, range => range.First <= codePoint && codePoint <= range.Last);
}
