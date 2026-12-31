using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// The unified format's hunks: each shows the runs that have no more than twice the context between them, with that many unchanged
/// lines around them.
/// </summary>
internal static class UnifiedFormat
{
    /// <summary>Writes every hunk.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="context">The unchanged lines shown before and after a change.</param>
    public static void Write(DiffFiles files, int context)
    {
        IReadOnlyList<ChangedRun> runs = files.Runs;
        for (int first = 0; first < runs.Count;)
        {
            int last = first;
            while (last + 1 < runs.Count && runs[last + 1].OldStart - runs[last].OldEnd <= 2 * context)
            {
                last++;
            }

            WriteHunk(files, context, first, last);
            first = last + 1;
        }
    }

    private static void WriteHunk(DiffFiles files, int context, int first, int last)
    {
        IReadOnlyList<ChangedRun> runs = files.Runs;
        int oldStart = Math.Max(runs[first].OldStart - context, 0);
        int oldEnd = Math.Min(runs[last].OldEnd + context, files.Old.Count);
        int newStart = runs[first].NewStart - (runs[first].OldStart - oldStart);
        int newEnd = runs[last].NewEnd + (oldEnd - runs[last].OldEnd);
        files.Output.Write($"@@ -{Range(oldStart, oldEnd)} +{Range(newStart, newEnd)} @@\n");
        int shown = oldStart;
        for (int index = first; index <= last; index++)
        {
            ChangedRun run = runs[index];
            files.WriteLines(files.Old, shown, run.OldStart, " ");
            files.WriteLines(files.Old, run.OldStart, run.OldEnd, "-");
            files.WriteLines(files.New, run.NewStart, run.NewEnd, "+");
            shown = run.OldEnd;
        }

        files.WriteLines(files.Old, shown, oldEnd, " ");
    }

    // One line is its number; none is the line it follows and 0.
    private static string Range(int start, int end) => (end - start) switch
    {
        0 => string.Create(CultureInfo.InvariantCulture, $"{start},0"),
        1 => (start + 1).ToString(CultureInfo.InvariantCulture),
        int count => string.Create(CultureInfo.InvariantCulture, $"{start + 1},{count}"),
    };
}
