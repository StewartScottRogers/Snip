namespace Snip.Diff.Comparison;

/// <summary>
/// Chooses the lines of one file that are left out of the search and marked changed. A line the other file does not have is
/// changed whatever else is. A line the other file has very many times, such as an empty one, is left out too when it lies well
/// inside a stretch of lines the other file does not have, so that a rewritten block is shown as one change and is not tied
/// together by such lines. The numbers were measured from the pinned diff's behaviour, not read from its source (ADR-0591).
/// </summary>
internal static class LeftOutLines
{
    private enum Fate
    {
        Searched,
        Unmatched,
        Frequent,
    }

    // At either end of a stretch, frequent lines are searched until this many unmatched lines stand together ...
    private const int UnmatchedThatEndTheSearch = 3;

    // ... or an unmatched line is met this far in.
    private const int FarIn = 8;

    /// <summary>Marks the lines of one file that are not to be searched.</summary>
    /// <param name="lines">The file's line numbers.</param>
    /// <param name="counts">How many times the other file has each number.</param>
    /// <param name="minimal">Whether only lines the other file does not have are left out, as <c>-d</c>.</param>
    /// <returns><see langword="true"/> for each line left out.</returns>
    public static bool[] Of(int[] lines, int[] counts, bool minimal = false)
    {
        int many = minimal ? int.MaxValue : Scaled(5, lines.Length / 64);
        Fate[] fates = [.. lines.Select(line => FateOf(counts[line], many))];
        SettleStretches(fates);

        return [.. fates.Select(fate => fate != Fate.Searched)];
    }

    // A stretch is the lines between two that are searched whatever else is.
    private static void SettleStretches(Fate[] fates)
    {
        for (int start = 0; start < fates.Length;)
        {
            int end = start;
            while (end < fates.Length && fates[end] != Fate.Searched)
            {
                end++;
            }

            if (end > start)
            {
                SettleStretch(fates.AsSpan(start, end - start));
            }

            start = end + 1;
        }
    }

    private static Fate FateOf(int count, int many)
    {
        if (count == 0)
        {
            return Fate.Unmatched;
        }

        return count > many ? Fate.Frequent : Fate.Searched;
    }

    // Doubled for each time the size can be quartered, so that it grows as the square root of the file does.
    private static int Scaled(int smallest, int size)
    {
        for (size >>= 2; size > 0; size >>= 2)
        {
            smallest *= 2;
        }

        return smallest;
    }

    // Decides which frequent lines of a stretch of unmatched and frequent lines are searched after all.
    private static void SettleStretch(Span<Fate> stretch)
    {
        // Only a frequent line with unmatched lines on both sides of it can be left out.
        int first = stretch.IndexOf(Fate.Unmatched);
        if (first < 0)
        {
            stretch.Fill(Fate.Searched);
            return;
        }

        int last = stretch.LastIndexOf(Fate.Unmatched);
        stretch[..first].Fill(Fate.Searched);
        stretch[(last + 1)..].Fill(Fate.Searched);
        Span<Fate> inner = stretch[first..(last + 1)];

        // Where more than a quarter are frequent, all of them are searched.
        if (inner.Count(Fate.Frequent) * 4 > inner.Length)
        {
            inner.Replace(Fate.Frequent, Fate.Searched);
            return;
        }

        SearchLongBlocks(inner, Scaled(1, inner.Length / 4) + 1);
        SearchNearTheStart(inner);
        inner.Reverse();
        SearchNearTheStart(inner);
        inner.Reverse();
    }

    // Frequent lines that stand this many together say something, and are searched.
    private static void SearchLongBlocks(Span<Fate> stretch, int longBlock)
    {
        int together = 0;
        for (int index = 0; index < stretch.Length; index++)
        {
            together = stretch[index] == Fate.Frequent ? together + 1 : 0;
            if (together == longBlock)
            {
                stretch[(index - together + 1)..(index + 1)].Fill(Fate.Searched);
            }
            else if (together > longBlock)
            {
                stretch[index] = Fate.Searched;
            }
        }
    }

    private static void SearchNearTheStart(Span<Fate> stretch)
    {
        int unmatched = 0;
        for (int index = 0; index < stretch.Length && unmatched < UnmatchedThatEndTheSearch; index++)
        {
            if (stretch[index] != Fate.Unmatched)
            {
                stretch[index] = Fate.Searched;
                unmatched = 0;
                continue;
            }

            if (index >= FarIn)
            {
                return;
            }

            unmatched++;
        }
    }
}
