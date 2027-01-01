using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Which sides a border style draws, and the lines and columns they take, as fzf 0.76.0's <c>tui.BorderShape</c>
/// methods and <c>borderLines</c> and <c>borderColumns</c> give them. <see cref="FzfBorderStyle.Undefined"/> draws no
/// side, as fzf turns an undefined <c>--border</c> into <c>none</c>.
/// </summary>
public static class FzfBorderEdges
{
    /// <summary>The columns a vertical side's glyph takes: one, or two under <c>--ambidouble</c> with Unicode.</summary>
    public static int VerticalGlyphWidth => FzfDisplayWidth.BorderGlyphColumns;

    /// <summary>The columns a left or right side takes: its glyph and the space fzf leaves beside it.</summary>
    public static int SideColumns => VerticalGlyphWidth + 1;

    /// <summary>Whether the style draws a top side.</summary>
    /// <param name="style">The border style.</param>
    /// <returns>True for the boxes, <c>horizontal</c> and <c>top</c>.</returns>
    public static bool HasTop(this FzfBorderStyle style) => IsBox(style) || style is FzfBorderStyle.Horizontal or FzfBorderStyle.Top;

    /// <summary>Whether the style draws a bottom side.</summary>
    /// <param name="style">The border style.</param>
    /// <returns>True for the boxes, <c>horizontal</c> and <c>bottom</c>.</returns>
    public static bool HasBottom(this FzfBorderStyle style) => IsBox(style) || style is FzfBorderStyle.Horizontal or FzfBorderStyle.Bottom;

    /// <summary>Whether the style draws a left side.</summary>
    /// <param name="style">The border style.</param>
    /// <returns>True for the boxes, <c>vertical</c> and <c>left</c>.</returns>
    public static bool HasLeft(this FzfBorderStyle style) => IsBox(style) || style is FzfBorderStyle.Vertical or FzfBorderStyle.Left;

    /// <summary>Whether the style draws a right side.</summary>
    /// <param name="style">The border style.</param>
    /// <returns>True for the boxes, <c>vertical</c> and <c>right</c>.</returns>
    public static bool HasRight(this FzfBorderStyle style) => IsBox(style) || style is FzfBorderStyle.Vertical or FzfBorderStyle.Right;

    /// <summary>
    /// Whether fzf prints a label on the style's border (<c>printLabel</c>): the boxes, <c>horizontal</c>, <c>top</c>
    /// and <c>bottom</c>.
    /// </summary>
    /// <param name="style">The border style.</param>
    /// <returns>True when a label is drawn.</returns>
    public static bool CarriesLabel(this FzfBorderStyle style) => style.HasTop() || style.HasBottom();

    /// <summary>The lines and columns each side of the style takes: one line above or below, <see cref="SideColumns"/> on the left or right.</summary>
    /// <param name="style">The border style.</param>
    /// <returns>The thickness of each side.</returns>
    public static FzfEdges Thickness(this FzfBorderStyle style) => new(
        style.HasTop() ? 1 : 0,
        style.HasRight() ? SideColumns : 0,
        style.HasBottom() ? 1 : 0,
        style.HasLeft() ? SideColumns : 0);

    /// <summary>The rectangle inside the style's border around <paramref name="window"/>, never narrower or shorter than zero.</summary>
    /// <param name="style">The border style.</param>
    /// <param name="window">The rectangle the border is drawn around, its sides included.</param>
    /// <returns>The rectangle the section's content is drawn in.</returns>
    public static FzfRectangle Inner(this FzfBorderStyle style, FzfRectangle window)
    {
        FzfEdges thickness = style.Thickness();
        return new FzfRectangle(
            window.Top + thickness.Top,
            window.Left + thickness.Left,
            Math.Max(0, window.Width - thickness.Left - thickness.Right),
            Math.Max(0, window.Height - thickness.Top - thickness.Bottom));
    }

    private static bool IsBox(FzfBorderStyle style) => style is FzfBorderStyle.Rounded or FzfBorderStyle.Sharp or FzfBorderStyle.Bold
        or FzfBorderStyle.Block or FzfBorderStyle.ThinBlock or FzfBorderStyle.Double or FzfBorderStyle.Dashed;
}
