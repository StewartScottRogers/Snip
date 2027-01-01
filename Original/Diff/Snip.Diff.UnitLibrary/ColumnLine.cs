namespace Snip.Diff;

/// <summary>
/// Writes a line cut to the width of a side by side column. What would pass the width is left out: a tab that would reach it, and with
/// <c>-t</c> the part of a tab that would pass it; a character that would, and every character after it, until a backspace or a CR brings the
/// column back. A CR is written and the column's start is returned to.
/// </summary>
/// <param name="output">Where the line goes.</param>
/// <param name="lines">Counts the columns a character takes.</param>
/// <param name="style">How the line is written.</param>
/// <param name="width">The column's width.</param>
internal sealed class ColumnLine(DiffByteOutput output, LineWriter lines, DiffLineStyle style, long width)
{
    private const int BlanksAtOnce = 4096;

    // The column the line has reached, which can pass the width, and the one after what was written last.
    private long column;
    private long written;

    /// <summary>Writes a line without its newline.</summary>
    /// <param name="line">The line.</param>
    /// <param name="origin">The column of the output the line's column starts at, a tab stop.</param>
    /// <returns>The column of the output after what was written.</returns>
    public long Write(ReadOnlySpan<byte> line, long origin)
    {
        column = 0;
        written = 0;
        while (!line.IsEmpty && line[0] != (byte)'\n')
        {
            line = line[WriteFirst(line, origin)..];
        }

        return origin + written;
    }

    /// <summary>Writes tabs and spaces from one column to another; with <c>-t</c> spaces alone.</summary>
    /// <param name="output">Where they go.</param>
    /// <param name="style">Whether tabs may be written, and their size.</param>
    /// <param name="from">The column reached.</param>
    /// <param name="to">The column to reach.</param>
    public static void WriteBlank(DiffByteOutput output, DiffLineStyle style, long from, long to)
    {
        if (!style.ExpandTabs)
        {
            long tabs = 0;
            for (long stop = from + style.TabSize - (from % style.TabSize); stop <= to; stop += style.TabSize)
            {
                tabs++;
                from = stop;
            }

            WriteRepeated(output, '\t', tabs);
        }

        WriteRepeated(output, ' ', to - from);
    }

    // A width and so a blank can be long, so it goes out a part at a time.
    private static void WriteRepeated(DiffByteOutput output, char blank, long count)
    {
        for (; count > 0; count -= BlanksAtOnce)
        {
            output.Write(new string(blank, (int)Math.Min(count, BlanksAtOnce)));
            output.EndLine();
        }
    }

    // Writes what fits of the character at the start and tells how many bytes it is.
    private int WriteFirst(ReadOnlySpan<byte> line, long origin)
    {
        switch (line[0])
        {
            case (byte)'\t':
                WriteTab();
                return 1;
            case (byte)'\r':
                output.Write("\r");
                WriteBlank(output, style, 0, origin);
                column = 0;
                written = 0;
                return 1;
            case (byte)'\b':
                WriteBackspace();
                return 1;
            default:
                WriteCharacter(line, out int length);
                return length;
        }
    }

    // A form feed or vertical tab is written without counting as written so far; every other character counts.
    private void WriteCharacter(ReadOnlySpan<byte> line, out int length)
    {
        column += lines.Columns(line, out length);
        if (column <= width)
        {
            output.Write(line[..length]);
            written = line[0] is (byte)'\f' or (byte)'\v' ? written : column;
        }
    }

    private void WriteTab()
    {
        long stop = column + style.TabSize - (column % style.TabSize);
        if (style.ExpandTabs && column <= width)
        {
            // Within the width the column goes no further than the spaces written.
            long end = Math.Min(stop, width);
            WriteRepeated(output, ' ', end - column);
            column = written = end;
            return;
        }

        // A tab is written only when it stops short of the width; with -t none is.
        column = stop;
        if (stop < width)
        {
            output.Write("\t");
            written = stop;
        }
    }

    // A backspace at the start is left out, as is one that leaves the column past the width. Where a tab or a character
    // was left out, spaces make up to the column instead.
    private void WriteBackspace()
    {
        if (column == 0 || --column >= width)
        {
            return;
        }

        if (written <= column)
        {
            WriteRepeated(output, ' ', column - written);
        }
        else
        {
            output.Write("\b");
        }

        written = column;
    }
}
