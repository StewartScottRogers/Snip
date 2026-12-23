using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.TerminalDevices;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// A minimal VT emulator: reads the bytes a program wrote to a terminal and keeps the cells the screen
/// shows, so tests can compare what fzf and <c>snip fuzzy</c> left on screen rather than their raw bytes
/// (ADR-0161). It interprets what fzf 0.76.0 and the Windows pseudo-console (ADR-0310) emit: the alternate screen (<c>ESC[?1049h/l</c>), wrap
/// (<c>?7</c>), cursor visibility (<c>?25</c>), synchronized output (<c>?2026</c>), cursor moves, erase,
/// insert and delete lines, scrolling and scroll regions, saved cursors, SGR (<see cref="SgrParser"/>) and
/// the C0 controls CR, LF, BS and TAB. Queries such as <c>ESC[6n</c>, mouse and paste modes, and every
/// other sequence are skipped whole. Wide characters take two cells, combining marks join the cell
/// before them, and writing past the bottom of the scroll region scrolls it. A line feed does not return
/// the carriage (the terminal runs with <c>-onlcr</c>).
/// </summary>
public sealed partial class AnsiScreen : IAnsiSequenceReceiver
{
    private const byte Backspace = 0x08;
    private const byte Tab = 0x09;
    private const byte LineFeed = 0x0A;
    private const byte VerticalTab = 0x0B;
    private const byte FormFeed = 0x0C;
    private const byte CarriageReturn = 0x0D;
    private const int TabStopWidth = 8;

    private readonly AnsiSequenceDecoder decoder;
    private readonly Dictionary<char, Action> escapeSequences;
    private int row;
    private int column;
    private bool wrapPending;
    private CellStyle style;
    private (int Row, int Column)? lastPrinted;

    /// <summary>A blank screen of the given size, cursor at the top left, showing the primary screen.</summary>
    /// <param name="size">The columns and rows, each at least 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is less than 1.</exception>
    public AnsiScreen(TerminalSize size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size.Columns, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(size.Rows, 1);
        Size = size;
        PrimaryFrame = new ScreenFrame(size);
        AlternateFrame = new ScreenFrame(size);
        scrollBottom = size.Rows - 1;
        decoder = new AnsiSequenceDecoder(this);
        escapeSequences = CreateEscapeSequenceTable();
        controlSequences = CreateControlSequenceTable();
        privateModes = CreatePrivateModeTable();
    }

    /// <summary>The screen's columns and rows.</summary>
    public TerminalSize Size { get; }

    /// <summary>The primary screen's cells, live: what a program leaves when it is not on the alternate screen.</summary>
    public ScreenFrame PrimaryFrame { get; }

    /// <summary>The alternate screen's cells, live; cleared each time <c>ESC[?1049h</c> enters it, kept after it is left.</summary>
    public ScreenFrame AlternateFrame { get; private set; }

    /// <summary>The screen being shown: <see cref="AlternateFrame"/> while it is active, otherwise <see cref="PrimaryFrame"/>.</summary>
    public ScreenFrame Frame => IsAlternateScreenActive ? AlternateFrame : PrimaryFrame;

    /// <summary>Whether <c>ESC[?1049h</c> has switched to the alternate screen and <c>ESC[?1049l</c> has not switched back.</summary>
    public bool IsAlternateScreenActive { get; private set; }

    /// <summary>The cursor's row, from zero.</summary>
    public int CursorRow => row;

    /// <summary>The cursor's column, from zero; it stays on the last column after a write fills the line.</summary>
    public int CursorColumn => column;

    /// <summary>Whether the cursor is shown (<c>ESC[?25h</c>, the default) or hidden (<c>ESC[?25l</c>).</summary>
    public bool IsCursorVisible { get; private set; } = true;

    /// <summary>Whether writing past the last column wraps to the next line (<c>ESC[?7h</c>, the default) or overwrites the last column (<c>ESC[?7l</c>).</summary>
    public bool IsAutoWrapEnabled { get; private set; } = true;

    /// <summary>Whether synchronized output is on (<c>ESC[?2026h</c>); it changes nothing on screen.</summary>
    public bool IsSynchronizedOutputActive { get; private set; }

    /// <summary>The style the next character is written in, as SGR codes set it.</summary>
    public CellStyle CurrentStyle => style;

    /// <summary>Reads the next chunk of a program's output; a character or sequence may continue in the next chunk.</summary>
    /// <param name="bytes">The bytes as written.</param>
    public void Write(ReadOnlySpan<byte> bytes) => decoder.Decode(bytes);

    /// <inheritdoc/>
    void IAnsiSequenceReceiver.Print(Rune rune)
    {
        UnicodeCategory category = Rune.GetUnicodeCategory(rune);
        if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format)
        {
            JoinLastPrinted(rune);
        }
        else if (category != UnicodeCategory.Control)
        {
            PrintCell(rune.ToString(), TerminalCellWidth.Of(rune));
        }
    }

    /// <inheritdoc/>
    void IAnsiSequenceReceiver.Execute(byte control)
    {
        lastPrinted = null;
        switch (control)
        {
            case Backspace:
                MoveCursorTo(row, column - 1);
                break;
            case Tab:
                MoveCursorTo(row, ((column / TabStopWidth) + 1) * TabStopWidth);
                break;
            case LineFeed or VerticalTab or FormFeed:
                Index();
                break;
            case CarriageReturn:
                MoveCursorTo(row, 0);
                break;
        }
    }

    /// <inheritdoc/>
    void IAnsiSequenceReceiver.EscapeSequence(string intermediates, char final)
    {
        lastPrinted = null;
        if (intermediates.Length == 0 && escapeSequences.TryGetValue(final, out Action? perform))
        {
            perform();
        }
    }

    private Dictionary<char, Action> CreateEscapeSequenceTable() => new()
    {
        ['7'] = SaveCursor,
        ['8'] = RestoreCursor,
        ['D'] = Index,
        ['E'] = NextLine,
        ['M'] = ReverseIndex,
    };

    private void NextLine()
    {
        Index();
        MoveCursorTo(row, 0);
    }

    private void PrintCell(string grapheme, int width)
    {
        lastPrinted = null;
        if (width > Size.Columns)
        {
            return;
        }

        if (wrapPending)
        {
            WrapToNextLine();
        }

        bool fits = column + width <= Size.Columns;
        if (!fits && !IsAutoWrapEnabled)
        {
            return;
        }

        if (!fits)
        {
            WrapToNextLine();
        }

        PutCell(grapheme, width);
    }

    private void PutCell(string grapheme, int width)
    {
        ClearWideCellsUnder(row, column, column + width - 1);
        Frame.Put(row, column, new ScreenCell(grapheme, width, style));
        lastPrinted = (row, column);
        if (column + width < Size.Columns)
        {
            column += width;
        }
        else
        {
            column = Size.Columns - 1;
            wrapPending = IsAutoWrapEnabled;
        }
    }

    private void ClearWideCellsUnder(int cellRow, int firstColumn, int lastColumn)
    {
        if (Frame[cellRow, firstColumn].Width == 0)
        {
            Frame.Put(cellRow, firstColumn - 1, ScreenCell.Blank);
        }

        if (Frame[cellRow, lastColumn].Width == 2)
        {
            Frame.Put(cellRow, lastColumn + 1, ScreenCell.Blank);
        }
    }

    private void JoinLastPrinted(Rune mark)
    {
        if (lastPrinted is (int markRow, int markColumn))
        {
            ScreenCell cell = Frame[markRow, markColumn];
            Frame.Put(markRow, markColumn, new ScreenCell(cell.Grapheme + mark.ToString(), cell.Width, cell.Style));
        }
    }

    private void WrapToNextLine()
    {
        MoveCursorTo(row, 0);
        Index();
    }

    private void MoveCursorTo(int targetRow, int targetColumn)
    {
        row = Math.Clamp(targetRow, 0, Size.Rows - 1);
        column = Math.Clamp(targetColumn, 0, Size.Columns - 1);
        wrapPending = false;
    }
}
