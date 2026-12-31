using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// The context format: each hunk shows the first file's lines and then the second's, a changed line marked <c>!</c>, a deleted one
/// <c>-</c> and an added one <c>+</c>. A file whose lines the hunk does not change is left out of it.
/// </summary>
internal static class ContextFormat
{
    /// <summary>Writes every hunk.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="context">The unchanged lines shown before and after a change.</param>
    /// <param name="headings">What heads each hunk.</param>
    public static void Write(DiffFiles files, int context, HunkHeadings headings)
    {
        foreach (Hunk hunk in Hunks.Of(files, context))
        {
            files.Output.Write("***************");
            if (headings.Before(hunk.OldStart) is { } heading)
            {
                files.Output.Write(" ");
                files.Output.Write(heading.Span);
            }

            files.Output.Write($"\n*** {NormalFormat.Range(hunk.OldStart, hunk.OldEnd - hunk.OldStart)} ****\n");
            WriteOld(files, hunk);
            files.Output.Write($"--- {NormalFormat.Range(hunk.NewStart, hunk.NewEnd - hunk.NewStart)} ----\n");
            WriteNew(files, hunk);
        }
    }

    private static void WriteOld(DiffFiles files, Hunk hunk)
    {
        ChangedRun[] runs = [.. Runs(files, hunk)];
        if (!Array.Exists(runs, run => run.OldCount > 0))
        {
            return;
        }

        int shown = hunk.OldStart;
        foreach (ChangedRun run in runs)
        {
            files.WriteLines(files.Old, shown, run.OldStart, "  ");
            files.WriteLines(files.Old, run.OldStart, run.OldEnd, run.NewCount > 0 ? "! " : "- ");
            shown = run.OldEnd;
        }

        files.WriteLines(files.Old, shown, hunk.OldEnd, "  ");
    }

    private static void WriteNew(DiffFiles files, Hunk hunk)
    {
        ChangedRun[] runs = [.. Runs(files, hunk)];
        if (!Array.Exists(runs, run => run.NewCount > 0))
        {
            return;
        }

        int shown = hunk.NewStart;
        foreach (ChangedRun run in runs)
        {
            files.WriteLines(files.New, shown, run.NewStart, "  ");
            files.WriteLines(files.New, run.NewStart, run.NewEnd, run.OldCount > 0 ? "! " : "+ ");
            shown = run.NewEnd;
        }

        files.WriteLines(files.New, shown, hunk.NewEnd, "  ");
    }

    private static IEnumerable<ChangedRun> Runs(DiffFiles files, Hunk hunk) =>
        Enumerable.Range(hunk.First, hunk.Last - hunk.First + 1).Select(index => files.Runs[index]);
}
