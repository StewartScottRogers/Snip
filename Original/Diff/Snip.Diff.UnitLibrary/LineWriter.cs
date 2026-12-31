using System.Buffers;
using System.Globalization;
using System.Text;

namespace Snip.Diff;

/// <summary>
/// Writes a file's line after its mark, as <c>-t</c>, <c>-T</c> and <c>--suppress-blank-empty</c> ask. Under <c>-t</c> a tab
/// takes the columns to the next tab stop, counted from the line's start: a backspace goes back one, a CR starts again, a control
/// character takes none, and in a UTF-8 locale a wide character takes two and a combining one none.
/// </summary>
/// <param name="output">Where the line goes.</param>
/// <param name="style">How it is written.</param>
/// <param name="utf8">Whether the locale is a UTF-8 one; otherwise each byte is a character.</param>
/// <param name="windows">Whether the bytes 0x80 to 0x9F and 0xAD take no column, as in the pinned Windows build.</param>
internal sealed class LineWriter(DiffByteOutput output, DiffLineStyle style, bool utf8, bool windows)
{
    private const int SpacesAtOnce = 4096;

    private static readonly UnicodeCategory[] TakeNoColumn =
        [UnicodeCategory.NonSpacingMark, UnicodeCategory.EnclosingMark, UnicodeCategory.Format, UnicodeCategory.Control];

    // East Asian characters that take two columns.
    private static readonly (int First, int Last)[] Wide =
    [
        (0x1100, 0x115F), (0x2E80, 0x303E), (0x3041, 0x33FF), (0x3400, 0x4DBF), (0x4E00, 0x9FFF), (0xA000, 0xA4CF),
        (0xAC00, 0xD7A3), (0xF900, 0xFAFF), (0xFE30, 0xFE4F), (0xFF00, 0xFF60), (0xFFE0, 0xFFE6), (0x1F300, 0x1F64F),
        (0x1F900, 0x1F9FF), (0x20000, 0x3FFFD),
    ];

    /// <summary>Colours the lines; nothing does unless a comparison is coloured.</summary>
    public DiffPaint Paint { get; init; } = new(null, output);

    /// <summary>Writes a mark and a line, newline included when it has one.</summary>
    /// <param name="mark">What goes before the line, such as <c>&gt; </c>; empty in a script.</param>
    /// <param name="line">The line.</param>
    /// <param name="colour">The colour of the mark and the line, which ends before the newline.</param>
    public void Write(string mark, ReadOnlySpan<byte> line, DiffColour colour = DiffColour.None)
    {
        string marked = Mark(mark, line);
        ReadOnlySpan<byte> contents = line is [.., (byte)'\n'] ? line[..^1] : line;
        Paint.Start(colour);
        output.Write(marked);
        if (style.ExpandTabs)
        {
            // The unified format writes its mark apart from the line, and so not again.
            WriteExpanded(mark.Length > 1 ? marked : string.Empty, contents);
        }
        else
        {
            output.Write(contents);
        }

        Paint.End(colour);
        output.Write(line[contents.Length..]);
    }

    // With -T a tab stands for the mark's last space, or follows a mark that ends otherwise.
    private string Mark(string mark, ReadOnlySpan<byte> line)
    {
        if (mark.Length == 0)
        {
            return mark;
        }

        string marked = style.InitialTab ? WithTab(mark) : mark;
        return style.SuppressBlankEmpty && line is [(byte)'\n'] ? marked.TrimEnd(' ', '\t') : marked;
    }

    private static string WithTab(string mark) => (mark.EndsWith(' ') ? mark[..^1] : mark) + "\t";

    // A backspace at the start of the line is left out, and after a CR inside it the given mark is written again.
    private void WriteExpanded(string mark, ReadOnlySpan<byte> line)
    {
        long column = 0;
        while (!line.IsEmpty)
        {
            int length = 1;
            switch (line[0])
            {
                case (byte)'\t':
                    int spaces = style.TabSize - (int)(column % style.TabSize);
                    WriteSpaces(spaces);
                    column += spaces;
                    break;
                case (byte)'\r':
                    WriteReturn(mark, line);
                    column = 0;
                    break;
                case (byte)'\b':
                    column = WriteBackspace(column);
                    break;
                default:
                    int columns = Columns(line, out length);
                    output.Write(line[..length]);
                    column += columns;
                    break;
            }

            line = line[length..];
        }
    }

    private void WriteReturn(string mark, ReadOnlySpan<byte> line)
    {
        output.Write("\r");
        if (line.Length > 1 && line[1] != (byte)'\n')
        {
            output.Write(mark);
        }
    }

    private long WriteBackspace(long column)
    {
        if (column == 0)
        {
            return 0;
        }

        output.Write("\b");
        return column - 1;
    }

    // A tab size can be very large, so the spaces go out a part at a time.
    private void WriteSpaces(int count)
    {
        for (; count > 0; count -= SpacesAtOnce)
        {
            output.Write(new string(' ', Math.Min(count, SpacesAtOnce)));
            output.EndLine();
        }
    }

    /// <summary>Counts the columns a character takes: none for a control character.</summary>
    /// <param name="line">What is left of a line, the character at its start.</param>
    /// <param name="length">How many bytes the character is.</param>
    /// <returns>The columns.</returns>
    public int Columns(ReadOnlySpan<byte> line, out int length)
    {
        length = 1;
        byte first = line[0];
        if (first < 0x80)
        {
            return first is >= 0x20 and < 0x7F ? 1 : 0;
        }

        return utf8 ? WideColumns(line, out length) : ByteColumns(first);
    }

    // 0xAD is the soft hyphen of the Windows build's character table.
    private int ByteColumns(byte value) => windows && value is < 0xA0 or 0xAD ? 0 : 1;

    private static int WideColumns(ReadOnlySpan<byte> line, out int length)
    {
        if (Rune.DecodeFromUtf8(line, out Rune rune, out length) != OperationStatus.Done)
        {
            // A byte that is not UTF-8 takes a column of its own.
            length = 1;
            return 1;
        }

        if (TakeNoColumn.Contains(Rune.GetUnicodeCategory(rune)))
        {
            return 0;
        }

        return Array.Exists(Wide, range => rune.Value >= range.First && rune.Value <= range.Last) ? 2 : 1;
    }
}
