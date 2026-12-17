namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Diffs two texts line by line as libgit2 does for bat (xdiff: Myers' algorithm, then each run of changes
/// slid as far down as equal lines allow), with no context lines.
/// </summary>
public static class LineDiff
{
    /// <summary>
    /// Compares two texts.
    /// </summary>
    /// <param name="oldLines">The old text's lines, without their line endings.</param>
    /// <param name="newLines">The new text's lines, without their line endings.</param>
    /// <returns>The hunks in order.</returns>
    public static IReadOnlyList<DiffHunk> Compare(IReadOnlyList<string> oldLines, IReadOnlyList<string> newLines)
    {
        ArgumentNullException.ThrowIfNull(oldLines);
        ArgumentNullException.ThrowIfNull(newLines);
        Dictionary<string, int> identities = new(StringComparer.Ordinal);
        ChangeMap before = new([.. oldLines.Select(line => Identity(identities, line))]);
        ChangeMap after = new([.. newLines.Select(line => Identity(identities, line))]);
        MyersDiff.MarkChanges(before, after);
        Compact(before, after);
        Compact(after, before);
        return Hunks(before, after);
    }

    private static int Identity(Dictionary<string, int> identities, string line)
    {
        if (!identities.TryGetValue(line, out int identity))
        {
            identity = identities.Count;
            identities.Add(line, identity);
        }

        return identity;
    }

    private static void Compact(ChangeMap file, ChangeMap other)
    {
        ChangeGroup group = file.FirstGroup();
        ChangeGroup otherGroup = other.FirstGroup();
        while (true)
        {
            if (!group.IsEmpty)
            {
                CompactGroup(file, other, ref group, ref otherGroup);
            }

            if (!file.NextGroup(ref group))
            {
                return;
            }

            other.NextGroup(ref otherGroup);
        }
    }

    private static void CompactGroup(ChangeMap file, ChangeMap other, ref ChangeGroup group, ref ChangeGroup otherGroup)
    {
        int size;
        (int EarliestEnd, int EndMatchingOther) slid;
        do
        {
            size = group.End - group.Start;
            slid = SlideThroughRange(file, other, ref group, ref otherGroup);
        }
        while (size != group.End - group.Start);

        if (group.End != slid.EarliestEnd && slid.EndMatchingOther != -1)
        {
            AlignWithOtherGroup(file, other, ref group, ref otherGroup);
        }
    }

    private static (int EarliestEnd, int EndMatchingOther) SlideThroughRange(ChangeMap file, ChangeMap other, ref ChangeGroup group, ref ChangeGroup otherGroup)
    {
        while (file.SlideUp(ref group))
        {
            other.PreviousGroup(ref otherGroup);
        }

        int earliestEnd = group.End;
        int endMatchingOther = otherGroup.IsEmpty ? -1 : group.End;
        while (file.SlideDown(ref group))
        {
            other.NextGroup(ref otherGroup);
            endMatchingOther = otherGroup.IsEmpty ? endMatchingOther : group.End;
        }

        return (earliestEnd, endMatchingOther);
    }

    private static void AlignWithOtherGroup(ChangeMap file, ChangeMap other, ref ChangeGroup group, ref ChangeGroup otherGroup)
    {
        while (otherGroup.IsEmpty)
        {
            file.SlideUp(ref group);
            other.PreviousGroup(ref otherGroup);
        }
    }

    private static List<DiffHunk> Hunks(ChangeMap before, ChangeMap after)
    {
        List<DiffHunk> hunks = [];
        int oldLine = 0;
        int newLine = 0;
        while (oldLine < before.Count || newLine < after.Count)
        {
            if (before.IsChanged(oldLine) || after.IsChanged(newLine))
            {
                hunks.Add(Hunk(before, ref oldLine, after, ref newLine));
                continue;
            }

            oldLine++;
            newLine++;
        }

        return hunks;
    }

    private static DiffHunk Hunk(ChangeMap before, ref int oldLine, ChangeMap after, ref int newLine)
    {
        int oldStart = oldLine;
        int newStart = newLine;
        while (before.IsChanged(oldLine))
        {
            oldLine++;
        }

        while (after.IsChanged(newLine))
        {
            newLine++;
        }

        int oldCount = oldLine - oldStart;
        int newCount = newLine - newStart;
        return new DiffHunk(oldCount == 0 ? oldStart : oldStart + 1, oldCount, newCount == 0 ? newStart : newStart + 1, newCount);
    }
}
