using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// Writes one frame row from left to right, as fzf's window prints a line: each grapheme in the next columns, and
/// nothing past the row's last column (a grapheme that would cross it is dropped, its columns still counted).
/// </summary>
/// <param name="frame">The frame.</param>
/// <param name="row">The frame row.</param>
/// <param name="left">The frame column the row starts at.</param>
/// <param name="columns">The columns the row has.</param>
internal sealed class FzfRowWriter(ScreenFrame frame, int row, int left, int columns)
{
    /// <summary>The next column, counted from the row's start.</summary>
    public int Column { get; private set; }

    /// <summary>Writes <paramref name="text"/> grapheme by grapheme; graphemes that take no columns are not drawn.</summary>
    /// <param name="text">The text, with no tabs.</param>
    /// <param name="style">Its style.</param>
    public void Write(string text, CellStyle style)
    {
        foreach (string grapheme in FzfRowText.GraphemesOf(text))
        {
            WriteGrapheme(grapheme, FzfRowText.WidthOf(grapheme), style);
        }
    }

    /// <summary>Writes one grapheme that takes <paramref name="width"/> columns.</summary>
    /// <param name="grapheme">The grapheme.</param>
    /// <param name="width">Its columns, 0 to 2.</param>
    /// <param name="style">Its style.</param>
    public void WriteGrapheme(string grapheme, int width, CellStyle style)
    {
        if (width > 0 && Column + width <= columns)
        {
            frame.Put(row, left + Column, new ScreenCell(grapheme, width, style));
        }

        Column += width;
    }

    /// <summary>Writes spaces from the next column up to <paramref name="toColumn"/>.</summary>
    /// <param name="toColumn">The column to stop before, counted from the row's start.</param>
    /// <param name="style">The spaces' style.</param>
    public void Fill(int toColumn, CellStyle style)
    {
        while (Column < toColumn)
        {
            WriteGrapheme(" ", 1, style);
        }
    }
}
