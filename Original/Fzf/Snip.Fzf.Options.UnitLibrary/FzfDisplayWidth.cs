using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace Snip.Fzf.Options;

/// <summary>
/// The terminal columns text takes, as fzf's uniseg counts them for its signs: each grapheme cluster
/// counts as its first visible character, two for East Asian wide and fullwidth characters and emoji
/// shown as pictures, none for control, combining and format characters and the line and paragraph
/// separators, one for the rest. Inside <see cref="CountAmbiguousAsWide"/> a character of ambiguous East Asian
/// width takes two.
/// </summary>
public static class FzfDisplayWidth
{
    private const int EmojiPresentationSelector = 0xFE0F;

    private static readonly FrozenSet<UnicodeCategory> ZeroWidthCategories = FrozenSet.Create(
        UnicodeCategory.Control, UnicodeCategory.NonSpacingMark, UnicodeCategory.EnclosingMark, UnicodeCategory.Format,
        UnicodeCategory.LineSeparator, UnicodeCategory.ParagraphSeparator);

    private static readonly (int First, int Last)[] WideRanges =
    [
        (0x1100, 0x115F), (0x231A, 0x231B), (0x2329, 0x232A), (0x23E9, 0x23EC), (0x23F0, 0x23F0),
        (0x23F3, 0x23F3), (0x25FD, 0x25FE), (0x2614, 0x2615), (0x2648, 0x2653), (0x267F, 0x267F),
        (0x2693, 0x2693), (0x26A1, 0x26A1), (0x26AA, 0x26AB), (0x26BD, 0x26BE), (0x26C4, 0x26C5),
        (0x26CE, 0x26CE), (0x26D4, 0x26D4), (0x26EA, 0x26EA), (0x26F2, 0x26F3), (0x26F5, 0x26F5),
        (0x26FA, 0x26FA), (0x26FD, 0x26FD), (0x2705, 0x2705), (0x270A, 0x270B), (0x2728, 0x2728),
        (0x274C, 0x274C), (0x274E, 0x274E), (0x2753, 0x2755), (0x2757, 0x2757), (0x2795, 0x2797),
        (0x27B0, 0x27B0), (0x27BF, 0x27BF), (0x2B1B, 0x2B1C), (0x2B50, 0x2B50), (0x2B55, 0x2B55),
        (0x2E80, 0x303E), (0x3041, 0x33FF), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xA000, 0xA4CF),
        (0xA960, 0xA97F), (0xAC00, 0xD7A3), (0xF900, 0xFAFF), (0xFE10, 0xFE19), (0xFE30, 0xFE6F),
        (0xFF00, 0xFF60), (0xFFE0, 0xFFE6), (0x16FE0, 0x16FE4), (0x17000, 0x18CFF), (0x1B000, 0x1B2FF),
        (0x1F004, 0x1F004), (0x1F0CF, 0x1F0CF), (0x1F18E, 0x1F18E), (0x1F191, 0x1F19A), (0x1F200, 0x1F251),
        (0x1F300, 0x1F64F), (0x1F680, 0x1F6FF), (0x1F7E0, 0x1F7EB), (0x1F90C, 0x1F9FF), (0x1FA70, 0x1FAFF),
        (0x20000, 0x2FFFD), (0x30000, 0x3FFFD),
    ];

    // fzf keeps this in a global of uniseg. Here it follows one run's own calls, so that runs in one process do not share it.
    private static readonly AsyncLocal<(bool Text, bool Borders)> Ambiguous = new();

    /// <summary>The columns a vertical box-drawing border character takes: two under <c>--ambidouble</c> with Unicode, else one.</summary>
    public static int BorderGlyphColumns => Ambiguous.Value.Borders ? 2 : 1;

    /// <summary>
    /// Sets how wide ambiguous-width characters are for what the caller runs until the result is disposed, as fzf's
    /// <c>--ambidouble</c> does. It does not reach other callers' work.
    /// </summary>
    /// <param name="wide">Whether they take two columns.</param>
    /// <param name="unicode">Whether borders are drawn with box-drawing characters (<c>--unicode</c>), which are ambiguous.</param>
    /// <returns>Restores what held before.</returns>
    public static IDisposable CountAmbiguousAsWide(bool wide, bool unicode)
    {
        (bool Text, bool Borders) before = Ambiguous.Value;
        Ambiguous.Value = (wide, wide && unicode);
        return new Restore(before);
    }

    /// <summary>The grapheme clusters of <paramref name="text"/>, in order.</summary>
    public static IEnumerable<string> Graphemes(string text)
    {
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            yield return elements.GetTextElement();
        }
    }

    /// <summary>The columns <paramref name="text"/> takes: the sum of its grapheme clusters' widths.</summary>
    public static int Of(string text) => Graphemes(text).Sum(OfGrapheme);

    /// <summary>The columns one grapheme cluster takes: its first visible character's, or two when it asks for emoji presentation.</summary>
    /// <param name="grapheme">One grapheme cluster.</param>
    /// <returns>0, 1 or 2.</returns>
    public static int OfGrapheme(string grapheme)
    {
        int width = grapheme.EnumerateRunes().Select(OfRune).FirstOrDefault(columns => columns > 0);
        return grapheme.EnumerateRunes().Any(rune => rune.Value == EmojiPresentationSelector) ? 2 : width;
    }

    private static int OfRune(Rune rune)
    {
        if (ZeroWidthCategories.Contains(Rune.GetUnicodeCategory(rune)))
        {
            return 0;
        }

        return IsIn(WideRanges, rune) || (Ambiguous.Value.Text && IsIn(FzfAmbiguousWidthRanges.All, rune)) ? 2 : 1;
    }

    private static bool IsIn((int First, int Last)[] ranges, Rune rune) =>
        Array.Exists(ranges, range => rune.Value >= range.First && rune.Value <= range.Last);

    private sealed class Restore((bool Text, bool Borders) before) : IDisposable
    {
        public void Dispose() => Ambiguous.Value = before;
    }
}
