namespace Snip.Diff.Comparison;

/// <summary>Compares the lines of two files and gives the runs that change the first into the second.</summary>
public static class LineComparison
{
    // The search gives up on the shortest edit only past this many steps, and past more for very large files.
    private const int SmallestCostLimit = 4096;

    /// <summary>Compares two files' lines.</summary>
    /// <param name="old">The first file's lines.</param>
    /// <param name="new">The second file's lines.</param>
    /// <param name="horizon">
    /// How many lines of the common beginning and end are compared along with what lies between: a run can be shown that far into
    /// them and no further. diff keeps as many as it shows lines of context.
    /// </param>
    /// <param name="cancellation">Stops the comparison.</param>
    /// <returns>The changed runs, in order.</returns>
    public static IReadOnlyList<ChangedRun> Compare(LineSet old, LineSet @new, int horizon, CancellationToken cancellation) =>
        Compare(old, @new, horizon, new LineKey(LineIgnore.None, utf8: true), cancellation);

    /// <summary>Compares two files' lines, taking lines with the same key as equal.</summary>
    /// <param name="old">The first file's lines.</param>
    /// <param name="new">The second file's lines.</param>
    /// <param name="horizon">How many lines of the common beginning and end are compared too.</param>
    /// <param name="key">What of a line is compared.</param>
    /// <param name="cancellation">Stops the comparison.</param>
    /// <returns>The changed runs, in order.</returns>
    public static IReadOnlyList<ChangedRun> Compare(LineSet old, LineSet @new, int horizon, LineKey key, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(old);
        ArgumentNullException.ThrowIfNull(@new);
        ArgumentNullException.ThrowIfNull(key);
        (int[] oldNumbers, int[] newNumbers, int distinct) = LineNumbering.Number(old, @new, key);
        (int before, int after) = CommonEnds(oldNumbers, newNumbers);
        before = Math.Max(before - horizon, 0);
        after = Math.Max(after - horizon, 0);
        int[] oldMiddle = oldNumbers[before..^after];
        int[] newMiddle = newNumbers[before..^after];
        IReadOnlyList<ChangedRun> runs = Compare(oldMiddle, newMiddle, distinct, CostLimit(oldMiddle.Length + newMiddle.Length), cancellation);
        return [.. runs.Select(run => run with { OldStart = run.OldStart + before, NewStart = run.NewStart + before })];
    }

    // How many lines the files have in common at their beginning, and how many at their end of what is left.
    private static (int Before, int After) CommonEnds(int[] old, int[] @new)
    {
        int before = old.AsSpan().CommonPrefixLength(@new);
        return (before, CommonLines.AtEnd(old.AsSpan(before), @new.AsSpan(before)));
    }

    internal static IReadOnlyList<ChangedRun> Compare(int[] old, int[] @new, int distinct, int costLimit, CancellationToken cancellation)
    {
        SearchedLines oldSearched = SearchedLines.Of(old, Counts(@new, distinct));
        SearchedLines newSearched = SearchedLines.Of(@new, Counts(old, distinct));
        (bool[] deletedOfSearched, bool[] addedOfSearched) =
            new ShortestEditSearch(oldSearched.Numbers, newSearched.Numbers, costLimit, cancellation).Run();
        bool[] deleted = oldSearched.Marks(deletedOfSearched, old.Length);
        bool[] added = newSearched.Marks(addedOfSearched, @new.Length);
        RunShifter.Shift(old, deleted, added);
        RunShifter.Shift(@new, added, deleted);
        return Runs(deleted, added);
    }

    internal static int CostLimit(int lines) => Math.Max(SmallestCostLimit, (int)Math.Sqrt(lines) * 4);

    private static List<ChangedRun> Runs(bool[] deleted, bool[] added)
    {
        List<ChangedRun> runs = [];
        int old = 0;
        int @new = 0;
        while (old < deleted.Length || @new < added.Length)
        {
            int oldEnd = EndOfRun(deleted, old);
            int newEnd = EndOfRun(added, @new);
            if (oldEnd > old || newEnd > @new)
            {
                runs.Add(new ChangedRun(old, oldEnd - old, @new, newEnd - @new));
                (old, @new) = (oldEnd, newEnd);
            }
            else
            {
                old++;
                @new++;
            }
        }

        return runs;
    }

    private static int EndOfRun(bool[] marks, int index)
    {
        while (index < marks.Length && marks[index])
        {
            index++;
        }

        return index;
    }

    private static int[] Counts(int[] lines, int distinct)
    {
        int[] counts = new int[distinct];
        foreach (int number in lines)
        {
            counts[number]++;
        }

        return counts;
    }

    // The lines of one file that are searched, and where each of them was.
    private readonly record struct SearchedLines(int[] Numbers, int[] Places)
    {
        public static SearchedLines Of(int[] lines, int[] otherCounts)
        {
            bool[] leftOut = LeftOutLines.Of(lines, otherCounts);
            int[] places = [.. Enumerable.Range(0, lines.Length).Where(index => !leftOut[index])];
            return new SearchedLines([.. places.Select(index => lines[index])], places);
        }

        public bool[] Marks(bool[] searchedMarks, int length)
        {
            bool[] marks = new bool[length];
            Array.Fill(marks, true);
            for (int index = 0; index < Places.Length; index++)
            {
                marks[Places[index]] = searchedMarks[index];
            }

            return marks;
        }
    }
}
