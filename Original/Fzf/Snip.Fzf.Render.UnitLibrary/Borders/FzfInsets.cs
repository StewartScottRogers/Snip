using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// <c>--margin</c> and <c>--padding</c> in lines and columns on one screen, as fzf 0.76.0's
/// <c>Terminal.adjustMarginAndPadding</c> works them out, and where they put the finder's border and content
/// (<c>Terminal.resizeWindows</c>).
/// </summary>
/// <param name="Screen">The space the finder has: the terminal, or the part <c>--height</c> gives it.</param>
/// <param name="Border">The style of the border around the finder (<c>--border</c>).</param>
/// <param name="MarginWithBorder">Each side's margin with the border's own lines and columns added, fzf's <c>marginInt</c>.</param>
/// <param name="Padding">Each side's padding, fzf's <c>paddingInt</c>.</param>
public sealed record FzfInsets(TerminalSize Screen, FzfBorderStyle Border, FzfEdges MarginWithBorder, FzfEdges Padding)
{
    /// <summary>fzf's <c>minWidth</c>: the fewest columns the finder keeps when margin and padding would leave less.</summary>
    public const int MinimumWidth = 4;

    /// <summary>
    /// fzf's <c>minHeight</c>: the fewest lines the finder keeps when margin and padding would leave less; one fewer
    /// without an input line, one fewer again without a separator, more with a preview above or below.
    /// </summary>
    public const int MinimumHeight = 3;

    /// <summary>The rectangle the border around the finder is drawn around: inside the margin, its sides included.</summary>
    public FzfRectangle BorderRectangle
    {
        get
        {
            FzfEdges thickness = Border.Thickness();
            return new FzfRectangle(
                MarginWithBorder.Top - thickness.Top,
                MarginWithBorder.Left - thickness.Left,
                Math.Max(0, Screen.Columns - MarginWithBorder.Left - MarginWithBorder.Right + thickness.Left + thickness.Right),
                Math.Max(0, Screen.Rows - MarginWithBorder.Top - MarginWithBorder.Bottom + thickness.Top + thickness.Bottom));
        }
    }

    /// <summary>The rectangle the finder's sections are laid out in: inside the margin, the border and the padding.</summary>
    public FzfRectangle ContentRectangle => new(
        MarginWithBorder.Top + Padding.Top,
        MarginWithBorder.Left + Padding.Left,
        Math.Max(0, Screen.Columns - MarginWithBorder.Left - MarginWithBorder.Right - Padding.Left - Padding.Right),
        Math.Max(0, Screen.Rows - MarginWithBorder.Top - MarginWithBorder.Bottom - Padding.Top - Padding.Bottom));

    /// <summary>
    /// The margin and padding on <paramref name="screen"/>, as fzf works them out: a fixed size is its whole number of
    /// lines or columns, a percentage is that share of the screen's height (top and bottom) or width (left and right)
    /// rounded down; the border's sides are added to the margin; and when margin and padding would leave fewer
    /// columns or lines than the minimum, both shrink in proportion (a margin never below the border's own side).
    /// </summary>
    /// <param name="screen">The space the finder has.</param>
    /// <param name="border">The style of the border around the finder.</param>
    /// <param name="margin">The <c>--margin</c> sides.</param>
    /// <param name="padding">The <c>--padding</c> sides.</param>
    /// <param name="minimumWidth">The fewest columns to keep: <see cref="MinimumWidth"/>, more with a preview beside the list.</param>
    /// <param name="minimumHeight">The fewest lines to keep: <see cref="MinimumHeight"/> or as its remarks adjust it.</param>
    /// <returns>The insets.</returns>
    public static FzfInsets From(TerminalSize screen, FzfBorderStyle border, FzfSides margin, FzfSides padding, int minimumWidth = MinimumWidth, int minimumHeight = MinimumHeight)
    {
        FzfEdges thickness = border.Thickness();
        int[] extra = [thickness.Top, thickness.Right, thickness.Bottom, thickness.Left];
        int[] marginLines = Sides(margin, screen);
        int[] paddingLines = Sides(padding, screen);
        for (int side = 0; side < 4; side++)
        {
            marginLines[side] += extra[side];
        }

        Shrink(1, 3, screen.Columns, minimumWidth, marginLines, paddingLines, extra);
        Shrink(0, 2, screen.Rows, minimumHeight, marginLines, paddingLines, extra);
        return new FzfInsets(screen, border, Edges(marginLines), Edges(paddingLines));
    }

    /// <summary>fzf's <c>sizeSpecToInt</c> for each side, top, right, bottom, left.</summary>
    private static int[] Sides(FzfSides sides, TerminalSize screen) =>
    [
        Lines(sides.Top, screen.Rows),
        Lines(sides.Right, screen.Columns),
        Lines(sides.Bottom, screen.Rows),
        Lines(sides.Left, screen.Columns),
    ];

    private static int Lines(FzfSize size, int whole) => size.IsPercent ? (int)(whole * size.Value * 0.01) : (int)size.Value;

    /// <summary>fzf's <c>adjust</c>: shrinks two opposite sides' margin and padding in proportion when they leave less than the minimum.</summary>
    private static void Shrink(int first, int second, int maximum, int minimum, int[] margin, int[] padding, int[] extra)
    {
        minimum = Math.Min(minimum, maximum);
        int taken = margin[first] + margin[second] + padding[first] + padding[second];
        if (maximum - taken >= minimum)
        {
            return;
        }

        int desired = maximum - minimum;
        padding[first] = desired * padding[first] / taken;
        padding[second] = desired * padding[second] / taken;
        margin[first] = Math.Max(extra[first], desired * margin[first] / taken);
        margin[second] = Math.Max(extra[second], desired * margin[second] / taken);
    }

    private static FzfEdges Edges(int[] sides) => new(sides[0], sides[1], sides[2], sides[3]);
}
