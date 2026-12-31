using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>Runs that are shown together, and the lines of each file shown with them.</summary>
/// <param name="First">The first run.</param>
/// <param name="Last">The last run.</param>
/// <param name="OldStart">The first line of the first file, from 0.</param>
/// <param name="OldEnd">The line of the first file after the last.</param>
/// <param name="NewStart">The first line of the second file, from 0.</param>
/// <param name="NewEnd">The line of the second file after the last.</param>
internal readonly record struct Hunk(int First, int Last, int OldStart, int OldEnd, int NewStart, int NewEnd);

/// <summary>
/// Puts runs into hunks: a run joins the one before it when no more than twice the context lies between them, or, when it is
/// ignorable, fewer lines than the context. A hunk whose runs are all ignorable is not shown.
/// </summary>
internal static class Hunks
{
    /// <summary>Gives the hunks that are shown.</summary>
    /// <param name="files">The compared files.</param>
    /// <param name="context">The unchanged lines shown before and after a change.</param>
    /// <returns>The hunks, in order.</returns>
    public static IEnumerable<Hunk> Of(DiffFiles files, int context)
    {
        IReadOnlyList<ChangedRun> runs = files.Runs;
        for (int first = 0; first < runs.Count;)
        {
            int last = first;
            while (last + 1 < runs.Count && Joins(runs[last], runs[last + 1], context))
            {
                last++;
            }

            if (Differs(runs, first, last))
            {
                yield return Around(files, context, first, last);
            }

            first = last + 1;
        }
    }

    private static bool Joins(ChangedRun before, ChangedRun after, int context) =>
        after.OldStart - before.OldEnd < (after.Ignorable ? context : (2L * context) + 1);

    private static bool Differs(IReadOnlyList<ChangedRun> runs, int first, int last)
    {
        for (int index = first; index <= last; index++)
        {
            if (!runs[index].Ignorable)
            {
                return true;
            }
        }

        return false;
    }

    private static Hunk Around(DiffFiles files, int context, int first, int last)
    {
        IReadOnlyList<ChangedRun> runs = files.Runs;
        int oldStart = Math.Max(runs[first].OldStart - context, 0);
        int oldEnd = Math.Min(runs[last].OldEnd + context, files.Old.Count);
        int newStart = runs[first].NewStart - (runs[first].OldStart - oldStart);
        int newEnd = runs[last].NewEnd + (oldEnd - runs[last].OldEnd);
        return new Hunk(first, last, oldStart, oldEnd, newStart, newEnd);
    }
}
