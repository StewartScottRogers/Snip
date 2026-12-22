namespace Snip.Gdu.Tui.Screen;

/// <summary>One character cell, or the second half of a wide character (empty text, width 0).</summary>
/// <param name="Text">The grapheme shown.</param>
/// <param name="Width">The columns it takes: 1, 2, or 0 for a second half.</param>
/// <param name="Style">How it is drawn.</param>
internal readonly record struct ScreenCell(string Text, int Width, CellStyle Style)
{
    /// <summary>A space.</summary>
    /// <param name="style">How it is drawn.</param>
    public static ScreenCell Space(CellStyle style) => new(" ", 1, style);
}
