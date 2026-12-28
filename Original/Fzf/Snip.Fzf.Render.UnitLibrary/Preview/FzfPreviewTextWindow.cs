using Snip.Fzf.Options;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The rectangle the preview's text is written in, with a cursor: fzf 0.76.0's <c>LightWindow.fill</c> and
/// <c>tui.WrapLine</c>. Text past the right edge goes on in the next row after the wrap sign.
/// </summary>
/// <param name="frame">The frame to draw in.</param>
/// <param name="area">The rectangle, blank, at least one row and one column.</param>
/// <param name="settings">The preview's settings.</param>
internal sealed class FzfPreviewTextWindow(ScreenFrame frame, FzfRectangle area, FzfPreviewSettings settings)
{
    private const string CarriageReturnSign = "␍";

    private readonly (string Text, int Width) sign = CutSign(settings, area.Width);

    /// <summary>The cursor's column in the rectangle, from zero; the width when the row is full.</summary>
    public int Column { get; private set; }

    /// <summary>The columns left in the cursor's row.</summary>
    public int ColumnsLeft => area.Width - Column;

    /// <summary>The rectangle's rows.</summary>
    public int Height => area.Height;

    /// <summary>The cursor's row in the rectangle, from zero.</summary>
    public int Row { get; private set; }

    /// <summary>Moves the cursor to a cell of the rectangle.</summary>
    /// <param name="row">The row, from zero.</param>
    /// <param name="column">The column, from zero.</param>
    public void MoveTo(int row, int column) => (Row, Column) = (row, column);

    /// <summary>Writes text without line feeds, wrapping it at the right edge.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">Its style; the wrap signs take it too, dimmed.</param>
    /// <returns>Where the cursor is left.</returns>
    public FzfPreviewFill Write(string text, CellStyle style)
    {
        List<(string Text, int Width)> rows = Wrap(text);
        PutInRow(rows[0], style);
        foreach ((string Text, int Width) row in rows.Skip(1))
        {
            if (LineFeed() == FzfPreviewFill.WindowFull)
            {
                return FzfPreviewFill.WindowFull;
            }

            Put(sign.Text, Dimmed(style));
            Column = sign.Width;
            PutInRow(row, style);
        }

        if (Column < area.Width)
        {
            return FzfPreviewFill.RoomLeft;
        }

        return LineFeed() == FzfPreviewFill.WindowFull ? FzfPreviewFill.WindowFull : FzfPreviewFill.NextRow;
    }

    /// <summary>Moves the cursor to the start of the last row, where fzf leaves it after an image.</summary>
    public void MoveToLastRow() => MoveTo(area.Height - 1, 0);

    /// <summary>Puts a sequence for the terminal at the cursor's cell, or at the row's last one when the row is full.</summary>
    /// <param name="sequence">The sequence.</param>
    /// <param name="print">Which drawing of the output this is.</param>
    public void PassThrough(string sequence, long print)
    {
        ScreenArea whole = new(area.Top, area.Left, area.Height, area.Width);
        frame.AddPassThrough(new ScreenPassThrough(area.Top + Row, area.Left + Math.Min(Column, area.Width - 1), sequence, whole, print));
    }

    /// <summary>
    /// fzf's <c>makeImageBorder</c>, what stands for an image with no room: a top edge of dashes in the cursor's row and
    /// sides of dashes in every row below it.
    /// </summary>
    /// <param name="style">The preview's own colours.</param>
    public void DrawImageFrame(CellStyle style)
    {
        (char left, char edge, char right, char side) = settings.Unicode ? ('┌', '╌', '┐', '╎') : ('+', '-', '+', '|');
        int inner = Math.Max(0, area.Width - 2);
        string top = left + new string(edge, inner) + right;
        string sides = side + new string(' ', inner) + side;
        for (int row = Row; row < area.Height; row++)
        {
            string shown = row == Row ? top : sides;
            FrameText.Print(frame, area.Top + row, area.Left, shown[..Math.Min(shown.Length, area.Width)], style);
        }
    }

    /// <summary>Writes the wrap sign at the start of a row; a sign as wide as the rectangle leaves the cursor at the end of the sign's row.</summary>
    /// <param name="style">The preview's own colours.</param>
    public void WriteWrapSign(CellStyle style)
    {
        if (Write(settings.WrapSign, Dimmed(style)) == FzfPreviewFill.NextRow)
        {
            Row--;
            Column = area.Width;
        }
    }

    /// <summary>Moves the cursor to the start of the next row, or leaves it when there is none.</summary>
    /// <returns><see cref="FzfPreviewFill.RoomLeft"/>, or <see cref="FzfPreviewFill.WindowFull"/> on the last row.</returns>
    public FzfPreviewFill LineFeed()
    {
        if (Row + 1 >= area.Height)
        {
            return FzfPreviewFill.WindowFull;
        }

        Row++;
        Column = 0;
        return FzfPreviewFill.RoomLeft;
    }

    /// <summary>Blanks the cursor's row and moves the cursor to its start.</summary>
    /// <param name="blank">The blank cells' style.</param>
    public void RestartRow(CellStyle blank)
    {
        Column = 0;
        FillRow(blank);
    }

    /// <summary>Fills the cursor's row with spaces from the cursor on, without moving it.</summary>
    /// <param name="style">The spaces' style.</param>
    public void FillRow(CellStyle style) => Put(new string(' ', ColumnsLeft), style);

    private static CellStyle Dimmed(CellStyle style) => style with { Attributes = style.Attributes | CellAttributes.Dim };

    /// <summary>The wrap sign, cut to the width as <c>util.Truncate</c> cuts it.</summary>
    private static (string Text, int Width) CutSign(FzfPreviewSettings settings, int width)
    {
        string text = FzfPreviewTabs.Cut(settings.WrapSign, width, settings.Tabstop).Text;
        return (text, FzfPreviewTabs.Expand(text, 0, settings.Tabstop).EndColumn);
    }

    /// <summary><c>tui.WrapLine</c>: the text of each row, with its width; the rows after the first are shorter by the wrap sign.</summary>
    private List<(string Text, int Width)> Wrap(string text)
    {
        List<(string Text, int Width)> rows = [];
        int limit = area.Width - Column;
        int rowStart = 0;
        int position = 0;
        int width = 0;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            int graphemeWidth = FzfPreviewTabs.WidthAt(grapheme, width, settings.Tabstop);
            if (width + graphemeWidth > limit)
            {
                rows.Add((text[rowStart..position], width));
                rowStart = position;
                width = 0;
                limit = Math.Max(1, area.Width - settings.WrapSignWidth);
            }

            width += graphemeWidth;
            position += grapheme.Length;
        }

        rows.Add((text[rowStart..], width));
        return rows;
    }

    /// <summary>Draws a row's text and moves the cursor past it; a full row takes none.</summary>
    private void PutInRow((string Text, int Width) row, CellStyle style)
    {
        if (Column < area.Width)
        {
            Put(row.Text, style);
            Column += row.Width;
        }
    }

    /// <summary>Draws text from the cursor on, a carriage return as a dimmed <c>␍</c>, without moving the cursor.</summary>
    private void Put(string text, CellStyle style)
    {
        int row = area.Top + Row;
        int column = area.Left + Column;
        foreach (string grapheme in FzfDisplayWidth.Graphemes(text))
        {
            bool isCarriageReturn = grapheme == "\r";
            FrameText.Print(frame, row, column, isCarriageReturn ? CarriageReturnSign : grapheme, isCarriageReturn ? Dimmed(style) : style);
            column += FzfPreviewTabs.WidthAt(grapheme, 0, settings.Tabstop);
        }
    }
}
