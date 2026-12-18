using System.Collections.Frozen;
using Snip.Fzf.Options.Typed.Border;

namespace Snip.Fzf.Render.Borders;

/// <summary>The characters a border is drawn with, fzf 0.76.0's <c>tui.BorderStyle</c> as <c>tui.MakeBorderStyle</c> builds it.</summary>
/// <param name="Top">The top side.</param>
/// <param name="Bottom">The bottom side.</param>
/// <param name="Left">The left side.</param>
/// <param name="Right">The right side.</param>
/// <param name="TopLeft">The top left corner.</param>
/// <param name="TopRight">The top right corner.</param>
/// <param name="BottomLeft">The bottom left corner.</param>
/// <param name="BottomRight">The bottom right corner.</param>
/// <param name="LeftMid">Where a separator meets the left side.</param>
/// <param name="RightMid">Where a separator meets the right side.</param>
public sealed record FzfBorderGlyphs(
    string Top,
    string Bottom,
    string Left,
    string Right,
    string TopLeft,
    string TopRight,
    string BottomLeft,
    string BottomRight,
    string LeftMid,
    string RightMid)
{
    private static readonly FzfBorderGlyphs Blank = new(" ", " ", " ", " ", " ", " ", " ", " ", " ", " ");

    private static readonly FzfBorderGlyphs Ascii = new("-", "-", "|", "|", "+", "+", "+", "+", "+", "+");

    private static readonly FzfBorderGlyphs Rounded = new("─", "─", "│", "│", "╭", "╮", "╰", "╯", "├", "┤");

    private static readonly FrozenDictionary<FzfBorderStyle, FzfBorderGlyphs> Unicode = new Dictionary<FzfBorderStyle, FzfBorderGlyphs>
    {
        [FzfBorderStyle.Sharp] = new("─", "─", "│", "│", "┌", "┐", "└", "┘", "├", "┤"),
        [FzfBorderStyle.Bold] = new("━", "━", "┃", "┃", "┏", "┓", "┗", "┛", "┣", "┫"),
        [FzfBorderStyle.Block] = new("▀", "▄", "▌", "▐", "▛", "▜", "▙", "▟", "▌", "▐"),
        [FzfBorderStyle.ThinBlock] = new("▔", "▁", "▏", "▕", "🭽", "🭾", "🭼", "🭿", "▏", "▕"),
        [FzfBorderStyle.Double] = new("═", "═", "║", "║", "╔", "╗", "╚", "╝", "╠", "╣"),
        [FzfBorderStyle.Dashed] = new("╶", "╶", "┆", "┆", "╭", "╮", "╰", "╯", "├", "┤"),
    }.ToFrozenDictionary();

    /// <summary>
    /// The characters for <paramref name="style"/>: spaces for <c>none</c> (and an undefined style); fzf's ASCII set
    /// (<c>-</c>, <c>|</c>, <c>+</c>) under <c>--no-unicode</c>; otherwise the style's own box-drawing characters, the
    /// rounded set for <c>rounded</c> and the styles with no set of their own (<c>line</c>, <c>horizontal</c>,
    /// <c>vertical</c>, <c>top</c>, <c>bottom</c>, <c>left</c>, <c>right</c>, <c>inline</c>).
    /// </summary>
    /// <param name="style">The border style.</param>
    /// <param name="unicode">Whether fzf draws with Unicode characters (<c>--unicode</c>, the default).</param>
    /// <returns>The characters.</returns>
    public static FzfBorderGlyphs For(FzfBorderStyle style, bool unicode)
    {
        if (style is FzfBorderStyle.None or FzfBorderStyle.Undefined)
        {
            return Blank;
        }

        return unicode ? Unicode.GetValueOrDefault(style, Rounded) : Ascii;
    }
}
