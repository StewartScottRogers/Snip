using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Output;

/// <summary>
/// Turns the difference between the frame on screen and the next <see cref="ScreenFrame"/> into the
/// bytes a terminal draws it with, as fzf 0.76.0's light renderer does: each frame is one synchronized
/// update (<c>ESC[?2026h</c> ... <c>ESC[?2026l</c>) drawn with wrapping off (<c>ESC[?7l</c>) and the
/// cursor hidden (<c>ESC[?25l</c>), and ends with the cursor shown where the caller puts it. Only the
/// changed span of each changed row is drawn; a row that now ends sooner is cleared with <c>ESC[K</c>.
/// The cursor moves relative to the frame (<c>ESC[nA</c>, <c>ESC[nB</c>, <c>ESC[nG</c>, <c>CR</c>), so
/// the frame may start on any terminal row. The first frame, a frame of another size (a resize) and the
/// frame after <see cref="Invalidate"/> are drawn whole on a cleared screen (<c>ESC[J</c>). Replaying the
/// bytes through <c>AnsiScreen</c> gives the frame back (ADR-0161). The frame's pass-throughs are written after its cells,
/// each at its cell between <c>ESC 7</c> and <c>ESC 8</c>, as fzf's <c>PassThrough</c> does, when they differ from those on
/// screen; the cells of their areas are then all drawn again, which erases the image before (ADR-0537).
/// </summary>
/// <param name="colourDepth">The terminal's colour depth; <see cref="TerminalColourDepth.None"/> (<c>NO_COLOR</c>,
/// <c>--no-color</c>) draws no colour, only attributes. Every other depth draws a colour as the frame gives it,
/// as fzf does: the theme, not the writer, chooses colours the terminal has.</param>
public sealed partial class FzfFrameWriter(TerminalColourDepth colourDepth)
{
    private const string BeginFrame = "\u001b[?2026h\u001b[?7l\u001b[?25l";
    private const string EndFrame = "\u001b[?7h\u001b[?2026l";
    private const string ShowCursor = "\u001b[?25h";
    private const string MoveCursorHome = "\u001b[H";
    private const string EraseBelow = "\u001b[J";
    private const string EraseToEndOfLine = "\u001b[K";
    private const string SaveCursor = "\u001b7";
    private const string RestoreCursor = "\u001b8";

    private readonly StringBuilder output = new();
    private ScreenFrame? shown;
    private FrameCursor cursor;
    private bool isCursorKnown;
    private CellStyle? currentStyle;

    /// <summary>The colour depth the writer draws for.</summary>
    public TerminalColourDepth ColourDepth { get; } = colourDepth;

    /// <summary>Whether <see cref="EnterAlternateScreen"/> has switched to the alternate screen and <see cref="LeaveAlternateScreen"/> has not switched back.</summary>
    public bool IsAlternateScreenActive { get; private set; }

    /// <summary>Where the last write left the terminal's cursor, shown or hidden, counted from the frame's first row; the origin when nothing is drawn on this screen yet.</summary>
    public FrameCursor Cursor => isCursorKnown ? cursor : default;

    /// <summary>
    /// The bytes that switch to the alternate screen (<c>ESC[?1049h</c>). The next frame is drawn whole
    /// from the screen's top left corner.
    /// </summary>
    /// <returns>The bytes to write.</returns>
    public byte[] EnterAlternateScreen()
    {
        IsAlternateScreenActive = true;
        ForgetTerminalState();
        return "\u001b[?1049h"u8.ToArray();
    }

    /// <summary>
    /// The bytes that reset the style and switch back to the primary screen (<c>ESC[0m ESC[?1049l</c>).
    /// The next frame is drawn whole, from the cursor's row on the primary screen.
    /// </summary>
    /// <returns>The bytes to write.</returns>
    public byte[] LeaveAlternateScreen()
    {
        IsAlternateScreenActive = false;
        ForgetTerminalState();
        return "\u001b[0m\u001b[?1049l"u8.ToArray();
    }

    /// <summary>Forgets the frame on screen, so the next frame is drawn whole, as after something else drew over it.</summary>
    public void Invalidate() => shown = null;

    /// <summary>
    /// The bytes that change the screen from the last frame drawn to <paramref name="frame"/>, as one
    /// synchronized update. The first frame on the primary screen is drawn from the cursor's row.
    /// </summary>
    /// <param name="frame">The frame to show; the writer keeps a copy, so the caller may change it afterwards.</param>
    /// <param name="cursorAfter">Where to show the cursor afterwards, or null to leave it hidden.</param>
    /// <returns>The bytes to write, in one write.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="frame"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cursorAfter"/> is outside the frame.</exception>
    public byte[] Render(ScreenFrame frame, FrameCursor? cursorAfter)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (cursorAfter is FrameCursor target)
        {
            ThrowIfOutside(frame.Size, target);
        }

        output.Clear().Append(BeginFrame);
        ScreenFrame before = shown is not null && shown.Size == frame.Size ? shown : ClearForWholeFrame(frame.Size);
        DrawChanges(before, frame);
        PlaceCursor(cursorAfter);
        output.Append(EndFrame);
        shown = Copy(frame);
        return Encoding.UTF8.GetBytes(output.ToString());
    }

    /// <summary>Writes the bytes of <see cref="Render"/> to a terminal in one write.</summary>
    /// <param name="terminal">The terminal to draw on.</param>
    /// <param name="frame">The frame to show.</param>
    /// <param name="cursorAfter">Where to show the cursor afterwards, or null to leave it hidden.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the frame is written.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="terminal"/> or <paramref name="frame"/> is null.</exception>
    public ValueTask WriteFrameAsync(IFzfTerminal terminal, ScreenFrame frame, FrameCursor? cursorAfter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(terminal);
        return terminal.WriteAsync(Render(frame, cursorAfter), cancellationToken);
    }

    private static void ThrowIfOutside(TerminalSize size, FrameCursor target)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target.Row, "cursorAfter");
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(target.Row, size.Rows, "cursorAfter");
        ArgumentOutOfRangeException.ThrowIfNegative(target.Column, "cursorAfter");
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(target.Column, size.Columns, "cursorAfter");
    }

    private static ScreenFrame Copy(ScreenFrame frame)
    {
        ScreenFrame copy = new(frame.Size);
        for (int row = 0; row < frame.Size.Rows; row++)
        {
            for (int column = 0; column < frame.Size.Columns; column++)
            {
                copy.Put(row, column, frame[row, column]);
            }
        }

        foreach (ScreenPassThrough passThrough in frame.PassThroughs)
        {
            copy.AddPassThrough(passThrough);
        }

        return copy;
    }

    /// <summary>Draws the changed cells and, when the pass-throughs changed, their areas and then them.</summary>
    private void DrawChanges(ScreenFrame before, ScreenFrame after)
    {
        bool passThroughsChanged = !before.PassThroughs.SequenceEqual(after.PassThroughs);
        ScreenArea[] redrawn = passThroughsChanged ? [.. before.PassThroughs.Concat(after.PassThroughs).Select(passThrough => passThrough.Area).Distinct()] : [];
        for (int row = 0; row < after.Size.Rows; row++)
        {
            DrawRowChanges(before, after, row, redrawn);
        }

        if (passThroughsChanged)
        {
            WritePassThroughs(after);
        }
    }

    private void WritePassThroughs(ScreenFrame frame)
    {
        foreach (ScreenPassThrough passThrough in frame.PassThroughs)
        {
            MoveCursor(new FrameCursor(passThrough.Row, passThrough.Column));
            output.Append(SaveCursor).Append(passThrough.Sequence).Append(RestoreCursor);

            // The terminal's style is no longer known.
            currentStyle = null;
        }
    }

    private void ForgetTerminalState()
    {
        shown = null;
        isCursorKnown = false;
        currentStyle = null;
    }

    private ScreenFrame ClearForWholeFrame(TerminalSize size)
    {
        MoveToFrameOrigin();
        SetStyle(CellStyle.Default);
        output.Append(EraseBelow);
        return new ScreenFrame(size);
    }

    private void MoveToFrameOrigin()
    {
        FrameCursor origin = new(0, 0);
        if (IsAlternateScreenActive)
        {
            output.Append(MoveCursorHome);
        }
        else if (isCursorKnown)
        {
            MoveCursor(origin);
        }
        else
        {
            output.Append('\r');
        }

        cursor = origin;
        isCursorKnown = true;
    }

    private void PlaceCursor(FrameCursor? cursorAfter)
    {
        if (cursorAfter is FrameCursor target)
        {
            MoveCursor(target);
            output.Append(ShowCursor);
        }
    }

    private void MoveCursor(FrameCursor target)
    {
        int rows = target.Row - cursor.Row;
        if (rows < 0)
        {
            output.Append(CultureInfo.InvariantCulture, $"\u001b[{-rows}A");
        }
        else if (rows > 0)
        {
            output.Append(CultureInfo.InvariantCulture, $"\u001b[{rows}B");
        }

        if (target.Column != cursor.Column)
        {
            MoveToColumn(target.Column);
        }

        cursor = target;
    }

    private void MoveToColumn(int column)
    {
        if (column == 0)
        {
            output.Append('\r');
        }
        else
        {
            output.Append(CultureInfo.InvariantCulture, $"\u001b[{column + 1}G");
        }
    }

    private void SetStyle(CellStyle style)
    {
        CellStyle drawn = ColourDepth == TerminalColourDepth.None ? new CellStyle(TerminalColour.Default, TerminalColour.Default, style.Attributes) : style;
        if (currentStyle != drawn)
        {
            output.Append(SgrSequence.For(drawn));
            currentStyle = drawn;
        }
    }
}
