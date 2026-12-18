using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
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
            if (border.Label is not null)
            {
                PaintLabel(frame, window, border.Style, border.Label);
            }
        }

        return border.Style.Inner(window);
    }

    private static void PaintSides(ScreenFrame frame, FzfRectangle window, FzfBorder border)
    {
        FzfBorderStyle style = border.Style;
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(style, border.Unicode);
        if (style.HasTop())
        {
            PaintHorizontalLine(frame, window, 0, glyphs.Top, Caps(style, glyphs.TopLeft, glyphs.TopRight), border.CellStyle);
        }

        PaintVerticalSides(frame, window, style, glyphs, border.CellStyle);
        if (style.HasBottom())
        {
            PaintHorizontalLine(frame, window, window.Height - 1, glyphs.Bottom, Caps(style, glyphs.BottomLeft, glyphs.BottomRight), border.CellStyle);
        }
    }

    /// <summary>The corners a horizontal line ends in: each one only where the style has that side, otherwise none.</summary>
    private static (string Left, string Right) Caps(FzfBorderStyle style, string left, string right) =>
        (style.HasLeft() ? left : string.Empty, style.HasRight() ? right : string.Empty);

    /// <summary>fzf's <c>drawHLine</c>: the caps at the window's edges and the line between, spaces filling what a wide line character leaves.</summary>
    private static void PaintHorizontalLine(ScreenFrame frame, FzfRectangle window, int row, string line, (string Left, string Right) caps, CellStyle style)
    {
        int lineWidth = FzfDisplayWidth.Of(line);
        int width = Math.Max(0, window.Width - FzfDisplayWidth.Of(caps.Left) - FzfDisplayWidth.Of(caps.Right));
        int repeats = width / lineWidth;
        StringBuilder text = new(caps.Left);
        text.Insert(text.Length, line, repeats).Append(' ', width - (repeats * lineWidth)).Append(caps.Right);
        FrameText.Print(frame, window.Top + row, window.Left, text.ToString(), style);
    }

    private static void PaintVerticalSides(ScreenFrame frame, FzfRectangle window, FzfBorderStyle style, FzfBorderGlyphs glyphs, CellStyle cellStyle)
    {
        int firstRow = style.HasTop() ? 1 : 0;
        int lastRow = style.HasBottom() ? window.Height - 2 : window.Height - 1;
        int rightColumn = window.Left + window.Width - FzfDisplayWidth.Of(glyphs.Right) - 1;
        for (int row = window.Top + firstRow; row <= window.Top + lastRow; row++)
        {
            if (style.HasLeft())
            {
                FrameText.Print(frame, row, window.Left, glyphs.Left + " ", cellStyle);
            }

            if (style.HasRight())
            {
                FrameText.Print(frame, row, rightColumn, " " + glyphs.Right, cellStyle);
            }
        }
    }

    /// <summary>
    /// fzf's <c>printLabel</c> for a label without colours: on the top line, or the bottom one for <c>bottom</c> borders
    /// and bottom positions; centred, from a column, or ending at a column from the right; cut to the window's width
    /// with the ellipsis. A label fzf would start left of the screen goes where fzf's ignored cursor movement leaves
    /// it, right of the border's last line (ADR-0166).
    /// </summary>
    private static void PaintLabel(ScreenFrame frame, FzfRectangle window, FzfBorderStyle style, FzfBorderLabel label)
    {
        string text = FirstLine(label.Text);
        int length = FzfDisplayWidth.Of(text);
        if (length == 0 || !style.CarriesLabel())
        {
            return;
        }

        int row = style == FzfBorderStyle.Bottom || label.Position.Bottom ? window.Height - 1 : 0;
        int column = window.Left + LabelColumn(window.Width, length, label.Position.Column);
        if (column < 0)
        {
            column = Math.Min(window.Left + window.Width, frame.Size.Columns - 1);
        }

        FrameText.Print(frame, window.Top + row, column, Fitted(text, length, window.Width, label.Ellipsis), label.Style);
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

    /// <summary>The label as it fits <paramref name="limit"/> columns: whole, or cut and ended with the ellipsis (itself cut to the limit).</summary>
    private static string Fitted(string text, int length, int limit, string ellipsis)
    {
        if (length <= limit)
        {
            return text;
        }

        string fittedEllipsis = Truncated(ellipsis, limit);
        return Truncated(text, limit - FzfDisplayWidth.Of(fittedEllipsis)) + fittedEllipsis;
    }

    /// <summary>fzf's <c>util.Truncate</c> and <c>trimRight</c>: the graphemes from the start while they fit <paramref name="limit"/> columns.</summary>
    private static string Truncated(string text, int limit)
    {
        StringBuilder kept = new();
        int width = 0;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            width += FzfDisplayWidth.OfGrapheme(grapheme);
            if (width > limit)
            {
                break;
            }

            kept.Append(grapheme);
        }

        return kept.ToString();
    }

    private static string FirstLine(string text)
    {
        int lineFeed = text.IndexOf('\n', StringComparison.Ordinal);
        return lineFeed < 0 ? text : text[..lineFeed];
    }
}
