using Snip.Fzf.Options;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Puts text into a <see cref="ScreenFrame"/> as fzf's renderer prints it on a terminal with automatic wrapping off:
/// grapheme by grapheme from a column, the cursor stopping on the last column so that later graphemes overwrite it,
/// and a grapheme that does not fit dropped.
/// </summary>
internal static class FrameText
{
    /// <summary>Prints <paramref name="text"/> on a row from a column; cells left of the frame or on a row outside it are not drawn.</summary>
    /// <param name="frame">The frame to draw in.</param>
    /// <param name="row">The row, from zero.</param>
    /// <param name="column">The column the first grapheme starts in, from zero; may be negative.</param>
    /// <param name="text">The text; graphemes that take no columns are skipped.</param>
    /// <param name="style">The style of every cell drawn.</param>
    /// <returns>The column text printed next starts in.</returns>
    public static int Print(ScreenFrame frame, int row, int column, string text, CellStyle style)
    {
        if (row >= 0 && row < frame.Size.Rows)
        {
            foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
            {
                column = PrintGrapheme(frame, row, column, grapheme, style);
            }
        }

        return column;
    }

    /// <summary>Prints one grapheme and gives the column the next one starts in.</summary>
    private static int PrintGrapheme(ScreenFrame frame, int row, int column, string grapheme, CellStyle style)
    {
        int width = FzfDisplayWidth.OfGrapheme(grapheme);
        if (width == 0 || column + width > frame.Size.Columns)
        {
            return column;
        }

        if (column >= 0)
        {
            frame.Put(row, column, new ScreenCell(grapheme, width, style));
        }

        return Math.Min(column + width, frame.Size.Columns - 1);
    }
}
