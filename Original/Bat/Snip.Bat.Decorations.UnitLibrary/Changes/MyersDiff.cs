namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Marks a shortest edit script between two line lists with Myers' O(ND) algorithm, after setting the
/// common prefix and suffix aside.
/// </summary>
internal static class MyersDiff
{
    /// <summary>Marks the lines of each side that the edit script deletes or inserts.</summary>
    public static void MarkChanges(ChangeMap before, ChangeMap after)
    {
        int[] a = before.Lines;
        int[] b = after.Lines;
        int start = Snake(new Range(a, 0, a.Length), new Range(b, 0, b.Length), 0, 0);
        int suffix = CommonSuffix(a, b, start);
        Mark(new Range(a, start, a.Length - suffix), before, new Range(b, start, b.Length - suffix), after);
    }

    private static int CommonSuffix(int[] a, int[] b, int prefix)
    {
        int suffix = 0;
        while (a.Length - suffix > prefix && b.Length - suffix > prefix && a[a.Length - suffix - 1] == b[b.Length - suffix - 1])
        {
            suffix++;
        }

        return suffix;
    }

    /// <summary>Follows equal lines diagonally from (x, y) and returns the x it stops at.</summary>
    private static int Snake(Range a, Range b, int x, int y)
    {
        while (x < a.Length && y < b.Length && a[x] == b[y])
        {
            x++;
            y++;
        }

        return x;
    }

    private static void Mark(Range a, ChangeMap before, Range b, ChangeMap after)
    {
        List<int[]> trace = Search(a, b);
        int x = a.Length;
        int y = b.Length;
        for (int d = trace.Count - 1; d > 0; d--)
        {
            int[] previous = trace[d - 1];
            int k = x - y;
            bool down = k == -d || (k != d && At(previous, d - 1, k - 1) < At(previous, d - 1, k + 1));
            int previousK = down ? k + 1 : k - 1;
            int previousX = At(previous, d - 1, previousK);
            int previousY = previousX - previousK;
            if (down)
            {
                after.Mark(b.Start + previousY, true);
            }
            else
            {
                before.Mark(a.Start + previousX, true);
            }

            (x, y) = (previousX, previousY);
        }
    }

    private static List<int[]> Search(Range a, Range b)
    {
        int max = a.Length + b.Length;
        int[] v = new int[(2 * max) + 3];
        List<int[]> trace = [];
        for (int d = 0; ; d++)
        {
            bool reachedEnd = Step(a, b, v, max + 1, d);
            trace.Add(v[(max + 1 - d)..(max + 2 + d)]);
            if (reachedEnd)
            {
                return trace;
            }
        }
    }

    private static bool Step(Range a, Range b, int[] v, int offset, int d)
    {
        for (int k = -d; k <= d; k += 2)
        {
            int start = StartX(v, offset, k, d);
            int x = Snake(a, b, start, start - k);
            v[offset + k] = x;
            if (x >= a.Length && x - k >= b.Length)
            {
                return true;
            }
        }

        return false;
    }

    private static int StartX(int[] v, int offset, int k, int d) =>
        k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1]) ? v[offset + k + 1] : v[offset + k - 1] + 1;

    private static int At(int[] snapshot, int d, int k) => snapshot[k + d];

    private readonly record struct Range(int[] Lines, int Start, int End)
    {
        public int Length => End - Start;

        public int this[int index] => Lines[Start + index];
    }
}
