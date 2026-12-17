using System.Globalization;
using System.Text;

namespace Snip.Eza.Render.Names;

/// <summary>Measures how many terminal columns a name takes, for the grid's column widths.</summary>
/// <remarks>
/// A combining mark, a format character or a control character takes none; an East Asian wide or full-width character
/// (CJK ideographs, Hangul, kana, full-width forms, the common emoji blocks) takes two; everything else, icons from the Private
/// Use Area included, takes one.
/// </remarks>
public static class NameWidth
{
    private static readonly (int First, int Last)[] WideRanges =
    [
        (0x1100, 0x115F), (0x2E80, 0x303E), (0x3041, 0x33FF), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xA000, 0xA4CF),
        (0xAC00, 0xD7A3), (0xF900, 0xFAFF), (0xFE30, 0xFE4F), (0xFF00, 0xFF60), (0xFFE0, 0xFFE6), (0x1F300, 0x1F64F),
        (0x1F900, 0x1F9FF), (0x20000, 0x3FFFD),
    ];

    /// <summary>Returns the columns a text takes.</summary>
    /// <param name="text">The text, without escape sequences.</param>
    /// <returns>The width in columns.</returns>
    public static int Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int width = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            width += Of(rune);
        }

        return width;
    }

    private static int Of(Rune rune)
    {
        UnicodeCategory category = Rune.GetUnicodeCategory(rune);
        if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format or UnicodeCategory.Control)
        {
            return 0;
        }

        int value = rune.Value;
        return WideRanges.Any(range => value >= range.First && value <= range.Last) ? 2 : 1;
    }
}
