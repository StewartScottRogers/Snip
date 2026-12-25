using System.Globalization;
using System.Text;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// Measures how many terminal columns text takes, as Miller's <c>lib.DisplayWidth</c> (the uniseg library's
/// <c>StringWidth</c>) does for XTAB and PPRINT alignment: each grapheme cluster takes the width of its first code point,
/// East Asian wide and fullwidth characters, emoji and regional indicators take two columns, control, format and
/// combining characters none, and a symbol followed by the emoji presentation selector U+FE0F two.
/// </summary>
internal static class DisplayWidth
{
    private const int EmojiPresentationSelector = 0xFE0F;

    private static readonly (int First, int Last)[] ZeroRanges =
    [
        (0x1160, 0x11FF), (0x1F3FB, 0x1F3FF),
    ];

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
        (0x1F004, 0x1F004), (0x1F0CF, 0x1F0CF), (0x1F18E, 0x1F18E), (0x1F191, 0x1F19A), (0x1F1E6, 0x1F1FF),
        (0x1F200, 0x1F251), (0x1F300, 0x1F64F), (0x1F680, 0x1F6FF), (0x1F7E0, 0x1F7EB), (0x1F90C, 0x1F9FF),
        (0x1FA70, 0x1FAFF), (0x20000, 0x2FFFD), (0x30000, 0x3FFFD),
    ];

    /// <summary>Gets the number of terminal columns <paramref name="text"/> takes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The width in columns.</returns>
    public static int Of(string text)
    {
        int width = 0;
        TextElementEnumerator clusters = StringInfo.GetTextElementEnumerator(text);
        while (clusters.MoveNext())
        {
            width += OfCluster(clusters.GetTextElement());
        }

        return width;
    }

    private static int OfCluster(string cluster)
    {
        Rune.DecodeFromUtf16(cluster, out Rune first, out _); // A byte that is not UTF-8 is as wide as U+FFFD.
        int width = OfRune(first);
        bool emojiPresentation = Rune.GetUnicodeCategory(first) == UnicodeCategory.OtherSymbol
            && cluster.Contains((char)EmojiPresentationSelector, StringComparison.Ordinal);
        return emojiPresentation ? 2 : width;
    }

    private static int OfRune(Rune rune)
    {
        if (IsZeroWidth(rune))
        {
            return 0;
        }

        return InRanges(WideRanges, rune.Value) ? 2 : 1;
    }

    private static bool IsZeroWidth(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.NonSpacingMark
            or UnicodeCategory.EnclosingMark or UnicodeCategory.Format
        || InRanges(ZeroRanges, rune.Value);

    private static bool InRanges((int First, int Last)[] ranges, int value)
    {
        foreach ((int first, int last) in ranges)
        {
            if (value >= first && value <= last)
            {
                return true;
            }
        }

        return false;
    }
}
