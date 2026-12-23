using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders.Labels;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Draws a section's border and its label into a <see cref="ScreenFrame"/>, as fzf 0.76.0's light renderer draws a
/// window's border (<c>LightWindow.drawBorder</c>, <c>drawHLine</c>) and the finder prints its label
/// (<c>Terminal.printLabel</c>, <c>printLabelAt</c>, <c>ansiLabelPrinter</c>).
/// </summary>
public static class FzfBorderPainter
{
    /// <summary>
    /// Draws <paramref name="border"/> around <paramref name="window"/>: the top and bottom sides as lines with their
    /// corners, the left side as its character and a space, the right side as a space and its character, all in the
    /// border's style; then its label, if any. A window with no rows draws nothing.
    /// </summary>
    /// <param name="frame">The frame to draw in; cells outside it are not drawn.</param>
    /// <param name="window">The rectangle the border is drawn around, its sides included.</param>
    /// <param name="border">The border.</param>
    /// <returns>The rectangle inside the border, where the section's content goes.</returns>
    public static FzfRectangle Paint(ScreenFrame frame, FzfRectangle window, FzfBorder border)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(border);
        if (window.Height > 0)
        {
            PaintSides(frame, window, border);
        }

        if (border.Label is not null)
        {
            PaintLabel(frame, window, border.Style, border.Label);
        }

        return border.Style.Inner(window);
    }

    /// <summary>
    /// fzf's <c>printLabel</c>: a label on the top line of a border, or on the bottom one for <c>bottom</c> borders and bottom
    /// positions; nothing on a style that carries no label or a window with no rows.
    /// </summary>
    internal static void PaintLabel(ScreenFrame frame, FzfRectangle window, FzfBorderStyle style, FzfBorderLabel label)
    {
        if (window.Height > 0 && style.CarriesLabel())
        {
            int row = style == FzfBorderStyle.Bottom || label.Position.Bottom ? window.Height - 1 : 0;
            PaintLabelOnRow(frame, window, window.Top + row, label);
        }
    }

    /// <summary>
    /// fzf's <c>printLabelAt</c>: a label on a row of the frame, across <paramref name="window"/>; centred, from a column, or
    /// ending at a column from the right; cut to the window's width by <see cref="FzfBorderLabelPrinter"/>. A label fzf would
    /// start left of the screen goes where <see cref="ColumnReached"/> says.
    /// </summary>
    internal static void PaintLabelOnRow(ScreenFrame frame, FzfRectangle window, int row, FzfBorderLabel label)
    {
        FzfBorderLabelPrinter printer = new(label);
        if (printer.Width == 0)
        {
            return;
        }

        int column = ColumnReached(window.Left + LabelColumn(window.Width, printer.Width, label.Position.Column), window, frame.Size.Columns);
        printer.Print(frame, row, column, Math.Max(0, window.Width));
    }

    /// <summary>
    /// Where the cursor is after fzf asks the terminal for <paramref name="column"/>, having just drawn a line across the window.
    /// Terminals read the <c>ESC[0G</c> it writes for column -1 as the first column, and ignore a negative number (ADR-0166).
    /// </summary>
    private static int ColumnReached(int column, FzfRectangle window, int screenColumns) => column switch
    {
        >= 0 => column,
        -1 => 0,
        _ => Math.Min(window.Left + window.Width, screenColumns - 1),
    };

    /// <summary>The border's top line across <paramref name="window"/>.</summary>
    internal static void PaintTopLine(ScreenFrame frame, FzfRectangle window, FzfBorder border)
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(border.Style, border.Unicode);
        PaintHorizontalLine(frame, window, window.Top, glyphs.Top, (glyphs.TopLeft, glyphs.TopRight), border);
    }

    /// <summary>The border's bottom line across <paramref name="window"/>.</summary>
    internal static void PaintBottomLine(ScreenFrame frame, FzfRectangle window, FzfBorder border)
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(border.Style, border.Unicode);
        PaintHorizontalLine(frame, window, window.Top + window.Height - 1, glyphs.Bottom, (glyphs.BottomLeft, glyphs.BottomRight), border);
    }

    /// <summary>
    /// fzf's <c>drawHLine</c> on a row of the frame: the ends at the window's edges, each only where the border has that side, and
    /// the line between, spaces filling what a wide line character leaves.
    /// </summary>
    internal static void PaintHorizontalLine(ScreenFrame frame, FzfRectangle window, int row, string line, (string Left, string Right) ends, FzfBorder border)
    {
        string left = border.Style.HasLeft() ? ends.Left : string.Empty;
        string right = border.Style.HasRight() ? ends.Right : string.Empty;
        int lineWidth = FzfDisplayWidth.Of(line);
        int width = Math.Max(0, window.Width - FzfDisplayWidth.Of(left) - FzfDisplayWidth.Of(right));
        int repeats = width / lineWidth;
        StringBuilder text = new(left);
        text.Insert(text.Length, line, repeats).Append(' ', width - (repeats * lineWidth)).Append(right);
        FrameText.Print(frame, row, window.Left, text.ToString(), border.CellStyle);
    }

    /// <summary>The border's left and right sides beside the rows of the frame from <paramref name="firstRow"/> to <paramref name="lastRow"/>, each with the space next to it.</summary>
    internal static void PaintVerticalSides(ScreenFrame frame, FzfRectangle window, FzfBorder border, int firstRow, int lastRow)
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(border.Style, border.Unicode);
        int rightColumn = window.Left + window.Width - FzfDisplayWidth.Of(glyphs.Right) - 1;
        for (int row = firstRow; row <= lastRow; row++)
        {
            if (border.Style.HasLeft())
            {
                FrameText.Print(frame, row, window.Left, glyphs.Left + " ", border.CellStyle);
            }

            if (border.Style.HasRight())
            {
                FrameText.Print(frame, row, rightColumn, " " + glyphs.Right, border.CellStyle);
            }
        }
    }

    private static void PaintSides(ScreenFrame frame, FzfRectangle window, FzfBorder border)
    {
        int bottom = window.Top + window.Height - 1;
        if (border.Style.HasTop())
        {
            PaintTopLine(frame, window, border);
        }

        PaintVerticalSides(frame, window, border, window.Top + (border.Style.HasTop() ? 1 : 0), bottom - (border.Style.HasBottom() ? 1 : 0));
        if (border.Style.HasBottom())
        {
            PaintBottomLine(frame, window, border);
        }
    }

    /// <summary>fzf's <c>printLabelAt</c>: the column in the window a label of <paramref name="length"/> columns starts in.</summary>
    private static int LabelColumn(int width, int length, int position)
    {
        if (position == 0)
        {
            return Math.Max(0, (width - length) / 2);
        }

        return position < 0 ? Math.Max(0, width + position + 1 - length) : Math.Min(position - 1, width - length);
    }
}
