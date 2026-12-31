using System.Text;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>The group and line formats of a run, parsed.</summary>
/// <param name="OldGroup">For lines of the first file alone.</param>
/// <param name="NewGroup">For lines of the second file alone.</param>
/// <param name="ChangedGroup">For lines replaced by others.</param>
/// <param name="UnchangedGroup">For lines the files have in common.</param>
/// <param name="OldLine">For each line <c>%&lt;</c> writes.</param>
/// <param name="NewLine">For each line <c>%&gt;</c> writes.</param>
/// <param name="UnchangedLine">For each line <c>%=</c> writes.</param>
internal sealed record DiffFormats(
    IReadOnlyList<FormatPart> OldGroup,
    IReadOnlyList<FormatPart> NewGroup,
    IReadOnlyList<FormatPart> ChangedGroup,
    IReadOnlyList<FormatPart> UnchangedGroup,
    IReadOnlyList<FormatPart> OldLine,
    IReadOnlyList<FormatPart> NewLine,
    IReadOnlyList<FormatPart> UnchangedLine);

/// <summary>
/// The output of <c>-D</c> and the <c>--GTYPE-group-format</c> and <c>--LTYPE-line-format</c> options: the whole of both files as
/// groups of lines, each written by the format of its kind. A change <c>-B</c> or <c>-I</c> ignores is part of the common lines
/// around it, which are the first file's.
/// </summary>
internal static class GroupFormats
{
    /// <summary>Writes both files.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="formats">The formats.</param>
    /// <param name="budget">What the run may still pad.</param>
    /// <param name="cancellation">Stops the writing.</param>
    public static void Write(DiffFiles files, DiffFormats formats, PaddingBudget budget, CancellationToken cancellation)
    {
        int old = 0;
        int @new = 0;
        foreach (ChangedRun run in files.Runs.Where(run => !run.Ignorable))
        {
            Group(formats.UnchangedGroup, old..run.OldStart, @new..run.NewStart);
            Group(OfKind(formats, run), run.OldStart..run.OldEnd, run.NewStart..run.NewEnd);
            (old, @new) = (run.OldEnd, run.NewEnd);
        }

        Group(formats.UnchangedGroup, old..files.Old.Count, @new..files.New.Count);

        // A group of no lines is not written.
        void Group(IReadOnlyList<FormatPart> format, Range oldLines, Range newLines)
        {
            cancellation.ThrowIfCancellationRequested();
            if (!oldLines.Start.Equals(oldLines.End) || !newLines.Start.Equals(newLines.End))
            {
                FormatPart.Write(format, new GroupScope(files, formats, budget, oldLines, newLines, cancellation));
            }
        }
    }

    private static IReadOnlyList<FormatPart> OfKind(DiffFormats formats, ChangedRun run)
    {
        if (run.OldCount == 0)
        {
            return formats.NewGroup;
        }

        return run.NewCount == 0 ? formats.OldGroup : formats.ChangedGroup;
    }

    // What a group's and a line's formats write alike.
    private abstract class Scope(DiffFiles files, PaddingBudget budget) : IFormatScope
    {
        protected DiffFiles Files => files;

        protected PaddingBudget Budget => budget;

        public abstract long Value(char letter);


        public void WriteText(ReadOnlySpan<byte> bytes)
        {
            files.Output.Write(bytes);
            files.Output.EndLine();
        }

        public void WriteNumber(PrintfSpec spec, char letter)
        {
            budget.Spend(spec.Padding);
            files.Output.Write(spec.Format(Value(letter)));
            files.Output.EndLine();
        }
    }

    private sealed class GroupScope(
        DiffFiles files,
        DiffFormats formats,
        PaddingBudget budget,
        Range old,
        Range @new,
        CancellationToken cancellation) : Scope(files, budget), IGroupScope
    {
        // e: the line before the group; f, l: its first and last; m: the line after; n: how many. Capitals are the second file's.
        public override long Value(char letter)
        {
            Range lines = char.IsAsciiLetterUpper(letter) ? @new : old;
            long start = lines.Start.Value;
            long end = lines.End.Value;
            ReadOnlySpan<long> values = [start, start + 1, end, end + 1, end - start];
            return values["eflmn".IndexOf(char.ToLowerInvariant(letter), StringComparison.Ordinal)];
        }

        public void WriteLines(char which)
        {
            (LineSet lines, Range range, IReadOnlyList<FormatPart> format) = which switch
            {
                '<' => (Files.Old, old, formats.OldLine),
                '>' => (Files.New, @new, formats.NewLine),
                _ => (Files.Old, old, formats.UnchangedLine),
            };
            for (int index = range.Start.Value; index < range.End.Value; index++)
            {
                cancellation.ThrowIfCancellationRequested();
                FormatPart.Write(format, new LineScope(Files, Budget, lines, index));
            }
        }
    }

    private sealed class LineScope(DiffFiles files, PaddingBudget budget, LineSet lines, int index) : Scope(files, budget), ILineScope
    {
        public override long Value(char letter) => index + 1L;

        public void WriteContents(bool withNewline)
        {
            ReadOnlySpan<byte> line = lines[index].Span;
            Files.Lines.Write(string.Empty, !withNewline && lines.EndsWithNewline(index) ? line[..^1] : line);
            Files.Output.EndLine();
        }
    }
}

/// <summary>
/// How much the number conversions of a run may still pad: a run whose output is held in memory, as the .NET API's and the MCP
/// server's is, ends when it is spent.
/// </summary>
/// <param name="columns">The columns, or <see langword="null"/> for no bound.</param>
internal sealed class PaddingBudget(long? columns)
{
    private long left = columns ?? 0;

    /// <summary>Takes columns from the budget.</summary>
    /// <param name="padding">The columns.</param>
    /// <exception cref="DiffTroubleException">It is spent.</exception>
    public void Spend(long padding)
    {
        if (columns is null)
        {
            return;
        }

        left -= padding;
        if (left < 0)
        {
            throw new DiffTroubleException(
                $"snip diff: the formats pad to more than {columns} columns in all, which is not held in memory.\n");
        }
    }
}
