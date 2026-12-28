using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Ansi;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// Draws the preview's lines, fzf 0.76.0's <c>renderPreviewText</c> and the parts of <c>extractColor</c> it works with. The
/// colours at the end of a line go on into the next one, unless the line was cut or filled its row exactly. A line's
/// pass-throughs are put where the line starts. A Sixel image takes the rows its pixels need where the terminal reports
/// its height in pixels, and otherwise, like an iTerm2 image, the preview's full height; one with no room gives fzf's
/// frame of dashes (<c>makeImageBorder</c>) instead.
/// </summary>
/// <param name="window">Where the text is written.</param>
/// <param name="settings">The preview's settings.</param>
/// <param name="wrap">Whether long lines wrap.</param>
/// <param name="wrapWord">Whether they wrap between words.</param>
/// <param name="plain">The preview's own colours.</param>
/// <param name="print">Which drawing of the output this is, for its pass-throughs.</param>
internal sealed class FzfPreviewTextPainter(FzfPreviewTextWindow window, FzfPreviewSettings settings, bool wrap, bool wrapWord, CellStyle plain, long print)
{
    private static readonly char[] LineEnds = ['\r', '\n'];

    private FzfAnsiState state = FzfAnsiState.None;
    private long lineBackground;
    private FzfPreviewFill lastFill;

    /// <summary>Whether text after the last written is drawn: the row has room, or the line wraps into the next one.</summary>
    private bool GoesOn => lastFill == FzfPreviewFill.RoomLeft || (wrap && lastFill == FzfPreviewFill.NextRow);

    /// <summary>Draws lines from the window's cursor on, until they end or the window is full.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="firstLine">The first of them to draw; the ones before it are scrolled off.</param>
    /// <returns>Whether the window is full, and the first line that ended with room left in its row (-1 for none).</returns>
    public (bool IsFull, int FirstEndedLine) Paint(IReadOnlyList<string> lines, int firstLine)
    {
        state = FzfAnsiState.None;
        int firstEndedLine = -1;
        for (int index = firstLine; index < lines.Count; index++)
        {
            bool hasRoomLeft = PaintLine(lines[index]);
            if (hasRoomLeft && firstEndedLine < 0)
            {
                firstEndedLine = index;
            }

            if (hasRoomLeft)
            {
                lastFill = EndLine();
            }

            if (lastFill == FzfPreviewFill.WindowFull)
            {
                return (true, firstEndedLine);
            }
        }

        return (false, firstEndedLine);
    }

    /// <summary>Draws a line and tells whether it left room in its last row; one with only pass-throughs takes no row.</summary>
    private bool PaintLine(string line)
    {
        (string text, IReadOnlyList<string> passThroughs) = FzfPreviewPassThroughs.Extract(line);
        text = text.TrimEnd(LineEnds).TrimStart('\r');
        lastFill = FzfPreviewFill.RoomLeft;
        if (!Place(passThroughs))
        {
            lastFill = FzfPreviewFill.WindowFull;
            return false;
        }

        if (passThroughs.Count > 0 && text.Length == 0)
        {
            return false;
        }

        PaintParts(text);
        return lastFill == FzfPreviewFill.RoomLeft;
    }

    /// <summary>
    /// Puts each of a line's pass-throughs where the line starts, moves below an image among them, and tells whether the
    /// window goes on.
    /// </summary>
    private bool Place(IReadOnlyList<string> passThroughs)
    {
        (int row, int column) = (window.Row, window.Column);
        foreach (string passThrough in passThroughs)
        {
            window.MoveTo(row, column);
            if (!PlaceOne(passThrough, row))
            {
                return false;
            }
        }

        return true;
    }

    private bool PlaceOne(string passThrough, int row)
    {
        double rows = FzfPreviewPassThroughs.RowsTaken(passThrough, window.Height, settings.TerminalSize);
        if (rows > window.Height - row)
        {
            window.DrawImageFrame(plain);
            return false;
        }

        window.PassThrough(settings.IsInTmux ? FzfPreviewPassThroughs.WrappedForTmux(passThrough) : passThrough, print);
        if (rows == 0)
        {
            return true;
        }

        if (rows == window.Height - row)
        {
            window.MoveToLastRow();
            return false;
        }

        window.MoveTo(row + (int)rows, 0);
        return true;
    }

    /// <summary>Draws a line's word-wrapped parts, or the whole line, until the window is full.</summary>
    private void PaintParts(string line)
    {
        state = state with { LineBackground = FzfAnsiState.Unset };
        IReadOnlyList<string> parts = wrapWord
            ? FzfPreviewWordWrap.Split(line, window.Column + window.ColumnsLeft, settings.WrapSignWidth, settings.Tabstop)
            : [line];
        PaintPart(parts[0]);
        foreach (string part in parts.Skip(1))
        {
            if (lastFill == FzfPreviewFill.RoomLeft)
            {
                lastFill = window.LineFeed();
            }

            if (lastFill == FzfPreviewFill.WindowFull)
            {
                return;
            }

            ContinueAfterWrapSign();
            PaintPart(part);
        }
    }

    /// <summary><c>extractColor</c> with <c>renderPreviewText</c>'s callback: draws each stretch between escape sequences in the state they leave.</summary>
    private void PaintPart(string part)
    {
        int position = 0;
        foreach (Match escape in FzfAnsiEscapes.In(part))
        {
            if (!PaintStretch(part[position..escape.Index]))
            {
                state = FzfAnsiState.None;
                return;
            }

            state = state.After(escape.Value);
            position = escape.Index + escape.Length;
        }

        PaintStretch(part[position..]);
    }

    /// <summary>Draws text in one style and tells whether the line goes on after it.</summary>
    private bool PaintStretch(string text)
    {
        if (text.Length > 0 && lastFill == FzfPreviewFill.NextRow)
        {
            ContinueAfterWrapSign();
        }

        (string shown, bool isCut) = Shown(text);
        lineBackground = state.LineBackground;
        (string expanded, int endColumn) = FzfPreviewTabs.Expand(shown, window.Column, settings.Tabstop);
        if (endColumn > window.Column)
        {
            lastFill = window.Write(expanded, state.Over(plain, settings.Colored));
        }

        return !isCut && GoesOn;
    }

    /// <summary>All of <paramref name="text"/> when it may wrap, otherwise what fits in the row, and whether it was cut.</summary>
    private (string Text, bool IsCut) Shown(string text) =>
        wrap ? (text, false) : FzfPreviewTabs.Cut(text, window.ColumnsLeft, settings.Tabstop);

    private void ContinueAfterWrapSign()
    {
        window.WriteWrapSign(plain);
        lastFill = FzfPreviewFill.RoomLeft;
    }

    /// <summary>Ends a line that left room in its row, filling the room when <c>ESC[K</c> asked for it.</summary>
    private FzfPreviewFill EndLine()
    {
        if (settings.Colored && lineBackground != FzfAnsiState.Unset)
        {
            CellStyle filled = new(plain.Foreground, FzfAnsiState.ColourOr(lineBackground, plain.Background), CellAttributes.None);
            window.FillRow(filled);
        }

        return window.LineFeed();
    }
}
