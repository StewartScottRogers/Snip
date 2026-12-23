using Snip.Gdu.Tui.Actions.Viewing.Wrapping;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// The lines read of a file and which rows of them are shown, scrolled as tview's <c>TextView</c>. Lines are wrapped only as
/// far as they are shown. gdu keeps every line it has read; this lets go of the ones farthest above once it
/// holds <paramref name="mostHeld"/> bytes.
/// </summary>
/// <param name="mostHeld">How much memory the lines may take before the first ones are let go, in bytes, roughly.</param>
internal sealed class ViewedLines(long mostHeld = ViewedLines.MostHeld)
{
    /// <summary>The default of what is held.</summary>
    public const long MostHeld = 64L << 20;

    // gdu reads on when fewer lines than this are left below.
    private const int LinesLeftBelow = 20;
    private const int BytesBesideText = 64;

    private static readonly HashSet<Movement> LeavesEnd = [Movement.Up, Movement.PageUp, Movement.First];

    private readonly List<string> lines = [];
    private readonly List<ViewedRow> rows = [];
    private int wrappedLines;
    private int width;
    private int height;
    private int offset;
    private bool followsEnd;
    private long held;
    private long linesRead;
    private long rowsLetGo;

    /// <summary>Gets a value indicating whether the size of the screen is known.</summary>
    public bool IsSized => width > 0;

    /// <summary>Gets a value indicating whether the first lines are no longer held.</summary>
    public bool HasLetGo => rowsLetGo > 0;

    /// <summary>Gets a value indicating whether the first row held is shown, and the file's rows above it are no longer held.</summary>
    public bool IsCutOffAbove => HasLetGo && offset == 0;

    private bool IsWrapped => wrappedLines == lines.Count;

    // A line feed ends the text, so an empty row follows the last line.
    private int RowCount => rows.Count + (IsWrapped && lines.Count > 0 ? 1 : 0);

    /// <summary>Tells whether gdu would read the next part before it goes further down. Where what is held takes too much memory, only when nearly all of it has been shown.</summary>
    public bool IsNearEnd()
    {
        WrapTo(offset + height + LinesLeftBelow);
        bool isNearInLines = height + offset + rowsLetGo > linesRead - LinesLeftBelow;
        return isNearInLines && (held <= mostHeld || offset + height > RowCount - LinesLeftBelow);
    }

    /// <summary>Adds the next lines of the file.</summary>
    /// <param name="read">The lines.</param>
    public void Add(IReadOnlyList<string> read)
    {
        if (held > mostHeld)
        {
            LetGoAbove();
        }

        lines.AddRange(read);
        linesRead += read.Count;
        held += read.Sum(HeldBy);
        Settle();
    }

    /// <summary>Fits the rows to the screen.</summary>
    /// <param name="columns">The width.</param>
    /// <param name="visibleRows">The height.</param>
    public void Resize(int columns, int visibleRows)
    {
        if (columns != width)
        {
            rows.Clear();
            wrappedLines = 0;
        }

        width = Math.Max(1, columns);
        height = visibleRows;
        Settle();
    }

    /// <summary>Scrolls.</summary>
    /// <param name="movement">Where to.</param>
    public void Move(Movement movement)
    {
        // As in tview, going down does not leave the end once G went there.
        followsEnd = movement == Movement.Last || (followsEnd && !LeavesEnd.Contains(movement));
        offset = movement == Movement.First ? 0 : offset + RowsMoved(movement);
        Settle();
    }

    /// <summary>The rows shown, without the empty one after the last line.</summary>
    /// <param name="style">How they are drawn.</param>
    public IEnumerable<StyledText> Draw(CellStyle style) => rows.Skip(offset).Take(height)
        .Select(row => ViewedLineWrap.Draw(lines[row.Line].Substring(row.Start, row.Length), style));

    private int RowsMoved(Movement movement) => movement switch
    {
        Movement.Up => -1,
        Movement.Down => 1,
        Movement.PageUp => -height,
        Movement.PageDown => height,
        _ => 0,
    };

    private static long HeldBy(string line) => (line.Length * (long)sizeof(char)) + BytesBesideText;

    private void Settle()
    {
        if (!IsSized)
        {
            return;
        }

        WrapTo(followsEnd ? int.MaxValue : offset + height + 1);
        offset = followsEnd ? RowCount : offset;
        offset = Math.Max(0, Math.Min(offset, RowCount - height));
    }

    private void WrapTo(int count)
    {
        while (rows.Count < count && !IsWrapped)
        {
            int line = wrappedLines++;
            rows.AddRange(ViewedLineWrap.Rows(lines[line], width).Select(row => new ViewedRow(line, row.Start, row.Length)));
        }
    }

    // Lets go of whole lines above the first row shown until a quarter of the room is free.
    private void LetGoAbove()
    {
        int gone = 0;
        int shownLine = offset < rows.Count ? rows[offset].Line : wrappedLines;
        while (gone < shownLine && held > mostHeld / 4 * 3)
        {
            held -= HeldBy(lines[gone]);
            gone++;
        }

        int goneRows = rows.FindIndex(row => row.Line >= gone);
        goneRows = goneRows < 0 ? rows.Count : goneRows;
        lines.RemoveRange(0, gone);
        rows.RemoveRange(0, goneRows);
        for (int index = 0; index < rows.Count; index++)
        {
            rows[index] = rows[index] with { Line = rows[index].Line - gone };
        }

        wrappedLines -= gone;
        offset -= goneRows;
        rowsLetGo += goneRows;
    }
}
