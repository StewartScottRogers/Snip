using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>Two compared files and where to write how they differ.</summary>
/// <param name="Old">The first file's lines.</param>
/// <param name="New">The second file's lines.</param>
/// <param name="Runs">The changed runs, in order.</param>
/// <param name="Output">Where the differences go.</param>
internal sealed record DiffFiles(LineSet Old, LineSet New, IReadOnlyList<ChangedRun> Runs, DiffByteOutput Output)
{
    /// <summary>Writes lines of one file, each after a mark, and says when the last has no newline.</summary>
    /// <param name="lines">The file's lines.</param>
    /// <param name="start">The first line, from 0.</param>
    /// <param name="end">The line after the last.</param>
    /// <param name="mark">What goes before each.</param>
    public void WriteLines(LineSet lines, int start, int end, string mark)
    {
        for (int index = start; index < end; index++)
        {
            Output.Write(mark);
            Output.Write(lines[index].Span);
            if (!lines.EndsWithNewline(index))
            {
                Output.Write("\n\\ No newline at end of file\n");
            }

            Output.EndLine();
        }
    }
}
