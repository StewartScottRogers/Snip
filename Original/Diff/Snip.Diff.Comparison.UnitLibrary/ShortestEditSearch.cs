namespace Snip.Diff.Comparison;

/// <summary>
/// Marks the lines to delete and add with the linear-space search of E. W. Myers, "An O(ND) Difference Algorithm and Its
/// Variations" (1986): it looks from both ends for the middle of a shortest edit, splits there and does the same to each half.
/// A search that has gone <see cref="costLimit"/> steps without meeting splits at the point that has got furthest, so that large,
/// very different files end in reasonable time with an edit that need not be the shortest.
/// </summary>
internal sealed class ShortestEditSearch
{
    private readonly int[] old;
    private readonly int[] @new;
    private readonly bool[] deleted;
    private readonly bool[] added;
    private readonly int costLimit;
    private readonly CancellationToken cancellation;

    // The furthest x reached on each diagonal x - y, forwards and backwards, offset so that the lowest diagonal is at 0.
    private readonly int[] forward;
    private readonly int[] backward;
    private readonly int offset;

    public ShortestEditSearch(int[] old, int[] @new, int costLimit, CancellationToken cancellation)
    {
        this.old = old;
        this.@new = @new;
        this.costLimit = costLimit;
        this.cancellation = cancellation;
        deleted = new bool[old.Length];
        added = new bool[@new.Length];
        offset = @new.Length + 1;
        forward = new int[old.Length + @new.Length + 3];
        backward = new int[old.Length + @new.Length + 3];
    }

    /// <summary>Marks every line that the edit deletes from the first sequence or adds from the second.</summary>
    /// <returns>A mark for each line of each sequence.</returns>
    public (bool[] Deleted, bool[] Added) Run()
    {
        // The parts still to compare; a stack in place of recursion, which a long unbalanced edit would overflow.
        Stack<Box> boxes = new();
        boxes.Push(new Box(0, old.Length, 0, @new.Length));
        while (boxes.TryPop(out Box box))
        {
            cancellation.ThrowIfCancellationRequested();
            box = Trim(box);
            if (box.OldStart == box.OldEnd || box.NewStart == box.NewEnd)
            {
                MarkAll(box);
                continue;
            }

            (int x, int y) = FindMiddle(box);
            boxes.Push(new Box(x, box.OldEnd, y, box.NewEnd));
            boxes.Push(new Box(box.OldStart, x, box.NewStart, y));
        }

        return (deleted, added);
    }

    private Box Trim(Box box)
    {
        (int oldStart, int oldEnd, int newStart, int newEnd) = box;
        int before = CommonLines.After(old.AsSpan(0, oldEnd), @new.AsSpan(0, newEnd), oldStart, newStart);
        (oldStart, newStart) = (oldStart + before, newStart + before);
        int after = CommonLines.AtEnd(old.AsSpan(oldStart, oldEnd - oldStart), @new.AsSpan(newStart, newEnd - newStart));
        return new Box(oldStart, oldEnd - after, newStart, newEnd - after);
    }

    private void MarkAll(Box box)
    {
        Array.Fill(deleted, true, box.OldStart, box.OldEnd - box.OldStart);
        Array.Fill(added, true, box.NewStart, box.NewEnd - box.NewStart);
    }

    // The point to split a trimmed box, neither of whose sides is empty, at.
    private (int X, int Y) FindMiddle(Box box)
    {
        Sweep down = new(box.OldStart - box.NewStart);
        Sweep up = new(box.OldEnd - box.NewEnd);
        bool odd = ((down.Middle - up.Middle) & 1) != 0;
        forward[offset + down.Middle] = box.OldStart;
        backward[offset + up.Middle] = box.OldEnd;
        for (int cost = 1; ; cost++)
        {
            // Under -d no cost limit ends this search, which for large, very different files goes on for minutes.
            cancellation.ThrowIfCancellationRequested();
            if (StepForward(box, ref down, up, odd) is { } met)
            {
                return met;
            }

            if (StepBackward(box, down, ref up, !odd) is { } back)
            {
                return back;
            }

            if (cost >= costLimit)
            {
                return Furthest(box, down, up);
            }
        }
    }

    // Widens the band of diagonals by one each way, or narrows it where the box ends; a new neighbour is marked as not reached.
    private void Widen(Box box, ref Sweep sweep, int[] reached, int notReached)
    {
        if (sweep.Low > box.OldStart - box.NewEnd)
        {
            sweep.Low--;
            reached[offset + sweep.Low - 1] = notReached;
        }
        else
        {
            sweep.Low++;
        }

        if (sweep.High < box.OldEnd - box.NewStart)
        {
            sweep.High++;
            reached[offset + sweep.High + 1] = notReached;
        }
        else
        {
            sweep.High--;
        }
    }

    private (int X, int Y)? StepForward(Box box, ref Sweep down, Sweep up, bool mayMeet)
    {
        Widen(box, ref down, forward, -1);
        for (int diagonal = down.High; diagonal >= down.Low; diagonal -= 2)
        {
            int fromLow = forward[offset + diagonal - 1];
            int fromHigh = forward[offset + diagonal + 1];
            int x = fromLow < fromHigh ? fromHigh : fromLow + 1;
            x += CommonLines.After(old.AsSpan(0, box.OldEnd), @new.AsSpan(0, box.NewEnd), x, x - diagonal);
            forward[offset + diagonal] = x;
            if (mayMeet && Met(up, diagonal, backward, forward))
            {
                return (x, x - diagonal);
            }
        }

        return null;
    }

    private (int X, int Y)? StepBackward(Box box, Sweep down, ref Sweep up, bool mayMeet)
    {
        Widen(box, ref up, backward, int.MaxValue);
        for (int diagonal = up.High; diagonal >= up.Low; diagonal -= 2)
        {
            int fromLow = backward[offset + diagonal - 1];
            int fromHigh = backward[offset + diagonal + 1];
            int x = fromLow < fromHigh ? fromLow : fromHigh - 1;
            x -= MatchedBefore(box, x, x - diagonal);
            backward[offset + diagonal] = x;
            if (mayMeet && Met(down, diagonal, backward, forward))
            {
                return (x, x - diagonal);
            }
        }

        return null;
    }


    // Whether the other search has reached this diagonal too, and the two have passed each other on it.
    private bool Met(Sweep other, int diagonal, int[] fromEnd, int[] fromStart) =>
        other.Holds(diagonal) && fromEnd[offset + diagonal] <= fromStart[offset + diagonal];

    // How many lines match going back from a point of the box.
    private int MatchedBefore(Box box, int x, int y) => x > box.OldStart && y > box.NewStart
        ? CommonLines.AtEnd(old.AsSpan(box.OldStart, x - box.OldStart), @new.AsSpan(box.NewStart, y - box.NewStart))
        : 0;

    // Of the points the two searches reached, the one that has covered most of the box from its own end; the backward search's
    // where both have covered as much.
    private (int X, int Y) Furthest(Box box, Sweep down, Sweep up)
    {
        Reached fromStart = FurthestForward(box, down);
        Reached fromEnd = FurthestBackward(box, up);
        Reached best = fromStart.Covered > fromEnd.Covered ? fromStart : fromEnd;
        return (best.X, best.Y);
    }

    private Reached FurthestForward(Box box, Sweep down)
    {
        Reached best = new(-1, 0, 0);
        for (int diagonal = down.High; diagonal >= down.Low; diagonal -= 2)
        {
            int x = Math.Min(forward[offset + diagonal], box.OldEnd);
            x = Math.Min(x, box.NewEnd + diagonal);
            int covered = x - box.OldStart + (x - diagonal - box.NewStart);
            best = covered > best.Covered ? new Reached(covered, x, x - diagonal) : best;
        }

        return best;
    }

    private Reached FurthestBackward(Box box, Sweep up)
    {
        Reached best = new(-1, 0, 0);
        for (int diagonal = up.High; diagonal >= up.Low; diagonal -= 2)
        {
            int x = Math.Max(backward[offset + diagonal], box.OldStart);
            x = Math.Max(x, box.NewStart + diagonal);
            int covered = box.OldEnd - x + (box.NewEnd - (x - diagonal));
            best = covered > best.Covered ? new Reached(covered, x, x - diagonal) : best;
        }

        return best;
    }

    // A point a search reached, and how many lines of both sides lie between it and that search's end of the box.
    private readonly record struct Reached(int Covered, int X, int Y);

    private readonly record struct Box(int OldStart, int OldEnd, int NewStart, int NewEnd);

    // The diagonals one search has reached: every other one from Low to High.
    private struct Sweep(int middle)
    {
        public readonly int Middle = middle;
        public int Low = middle;
        public int High = middle;

        public readonly bool Holds(int diagonal) => diagonal >= Low && diagonal <= High;
    }
}
