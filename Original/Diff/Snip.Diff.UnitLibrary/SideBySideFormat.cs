using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// diff's side by side format, <c>-y</c>: the first file's line in a left column, the second's in a right one and between them a
/// mark. A space is a common line, <c>|</c> a changed one (<c>\</c> or <c>/</c> when only the second or only the first file's ends
/// with a newline), <c>&lt;</c> a deleted one and <c>&gt;</c> an added one. A change <c>-B</c> or <c>-I</c> ignores is written among
/// the common lines, the lines one file has more of marked <c>(</c> or <c>)</c>. <c>--left-column</c> writes a common line once,
/// marked <c>(</c>.
/// </summary>
internal sealed class SideBySideFormat
{
    private readonly DiffFiles files;
    private readonly DiffLineStyle style;
    private readonly SideBySideStyle layout;
    private readonly ColumnLine half;
    private readonly long mark;
    private readonly long right;
    private int oldNext;
    private int newNext;

    private SideBySideFormat(DiffFiles files, DiffLineStyle style, SideBySideStyle layout)
    {
        this.files = files;
        this.style = style;
        this.layout = layout;

        // The right column starts at a tab stop, so that tabs can be written as they are; with -t every column is a stop.
        long tab = style.ExpandTabs ? 1 : style.TabSize;
        long width = layout.Width;
        long start = (width + tab + 3) / 2 / tab * tab;
        long half = Math.Max(0, Math.Min(start - 3, width - start));
        right = half > 0 ? start : width;
        mark = (half + right - 1) / 2;
        this.half = new ColumnLine(files.Output, files.Lines, style, half);
    }

    /// <summary>Writes both files side by side.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="style">How their lines are written.</param>
    /// <param name="layout">The width, and which common lines are written.</param>
    public static void Write(DiffFiles files, DiffLineStyle style, SideBySideStyle layout)
    {
        SideBySideFormat format = new(files, style, layout);
        foreach (ChangedRun run in files.Runs.Where(run => !run.Ignorable))
        {
            format.WriteCommon(run.OldStart, run.NewStart);
            format.WriteChanged(run);
        }

        format.WriteCommon(files.Old.Count, files.New.Count);
    }

    private void WriteChanged(ChangedRun run)
    {
        int paired = Math.Min(run.OldCount, run.NewCount);
        for (int index = 0; index < paired; index++)
        {
            WriteLine(run.OldStart + index, '|', run.NewStart + index);
        }

        for (int index = run.OldStart + paired; index < run.OldEnd; index++)
        {
            WriteLine(index, '<', null);
        }

        for (int index = run.NewStart + paired; index < run.NewEnd; index++)
        {
            WriteLine(null, '>', index);
        }

        oldNext = run.OldEnd;
        newNext = run.NewEnd;
    }

    // The lines before the next change. Those one file has more of come from ignored changes.
    private void WriteCommon(int oldEnd, int newEnd)
    {
        if (layout.SuppressCommonLines)
        {
            return;
        }

        while (oldNext < oldEnd && newNext < newEnd)
        {
            WriteBoth(oldNext++, newNext++);
        }

        while (newNext < newEnd)
        {
            WriteSecondOnly(newNext++);
        }

        while (oldNext < oldEnd)
        {
            WriteLine(oldNext++, '(', null);
        }
    }

    private void WriteBoth(int old, int @new)
    {
        if (layout.LeftColumn)
        {
            WriteLine(old, '(', null);
        }
        else
        {
            WriteLine(old, ' ', @new);
        }
    }

    // --left-column leaves out an ignored line of the second file alone.
    private void WriteSecondOnly(int @new)
    {
        if (!layout.LeftColumn)
        {
            WriteLine(null, ')', @new);
        }
    }

    // The line ends with a newline when either of the two it shows does.
    private void WriteLine(int? old, char between, int? @new)
    {
        DiffColour colour = ColourOf(between);
        files.Paint.Start(colour);
        (long at, bool oldEnds) = WriteLeft(old);
        bool newEnds = @new is { } line && files.New.EndsWithNewline(line);
        if (between != ' ')
        {
            WriteBlank(at, mark);
            files.Output.Write(Shown(between, oldEnds, newEnds).ToString());
            at = mark + 1;
        }

        if (@new is { } second)
        {
            WriteRight(at, files.New[second].Span);
        }

        if (oldEnds || newEnds)
        {
            files.Output.Write("\n");
        }

        // diff ends the colour of a line side by side after its newline.
        files.Paint.End(colour);
        files.Output.EndLine();
    }

    // Only the lines one file alone has are coloured.
    private static DiffColour ColourOf(char between) => between switch
    {
        '<' => DiffColour.Deleted,
        '>' => DiffColour.Added,
        _ => DiffColour.None,
    };

    // The column reached and whether the line ends with a newline.
    private (long At, bool Ends) WriteLeft(int? old) => old is { } first
        ? (half.Write(files.Old[first].Span, origin: 0), files.Old.EndsWithNewline(first))
        : (0, false);

    private static char Shown(char between, bool oldEnds, bool newEnds) => (between, oldEnds, newEnds) switch
    {
        ('|', false, true) => '\\',
        ('|', true, false) => '/',
        _ => between,
    };

    // Nothing is written before an empty line.
    private void WriteRight(long at, ReadOnlySpan<byte> line)
    {
        if (line is not [(byte)'\n'])
        {
            WriteBlank(at, right);
            half.Write(line, right);
        }
    }

    private void WriteBlank(long from, long to) => ColumnLine.WriteBlank(files.Output, style, from, to);
}
