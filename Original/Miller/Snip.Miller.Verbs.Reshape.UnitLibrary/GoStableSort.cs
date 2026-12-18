namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Go's <c>sort.SliceStable</c>: insertion sort over blocks of 20, then <c>symMerge</c>. Ported step for
/// step because <c>reshape -S -n</c> sorts with a comparison that calls equal numbers each less than
/// the other (<c>1</c> and <c>01</c>), so only Go's own sequence of swaps gives mlr's order.
/// </summary>
internal static class GoStableSort
{
    private const int BlockSize = 20;

    /// <summary>Sorts <paramref name="items"/> in place.</summary>
    /// <param name="items">The items.</param>
    /// <param name="less">Go's <c>less(i, j)</c>: whether the first precedes the second.</param>
    public static void Sort(string[] items, Func<string, string, bool> less)
    {
        int count = items.Length;
        int start = 0;
        for (int end = BlockSize; end <= count; end += BlockSize)
        {
            InsertionSort(items, less, start, end);
            start = end;
        }

        InsertionSort(items, less, start, count);
        for (int blockSize = BlockSize; blockSize < count; blockSize *= 2)
        {
            MergeBlocks(items, less, blockSize);
        }
    }

    private static void MergeBlocks(string[] items, Func<string, string, bool> less, int blockSize)
    {
        int count = items.Length;
        int start = 0;
        for (int end = 2 * blockSize; end <= count; end += 2 * blockSize)
        {
            SymMerge(items, less, start, start + blockSize, end);
            start = end;
        }

        int middle = start + blockSize;
        if (middle < count)
        {
            SymMerge(items, less, start, middle, count);
        }
    }

    private static void InsertionSort(string[] items, Func<string, string, bool> less, int start, int end)
    {
        for (int index = start + 1; index < end; index++)
        {
            for (int scan = index; scan > start && less(items[scan], items[scan - 1]); scan--)
            {
                Swap(items, scan, scan - 1);
            }
        }
    }

    private static void SymMerge(string[] items, Func<string, string, bool> less, int a, int m, int b)
    {
        if (m - a == 1)
        {
            InsertFirst(items, less, a, m, b);
            return;
        }

        if (b - m == 1)
        {
            InsertLast(items, less, a, m);
            return;
        }

        int mid = (a + b) >>> 1;
        int n = mid + m;
        (int start, int r) = m > mid ? (n - b, mid) : (a, m);
        int p = n - 1;
        while (start < r)
        {
            int c = (start + r) >>> 1;
            (start, r) = !less(items[p - c], items[c]) ? (c + 1, r) : (start, c);
        }

        int end = n - start;
        MergeHalves(items, less, (a, m, b), (start, mid, end));
    }

    private static void MergeHalves(string[] items, Func<string, string, bool> less, (int A, int M, int B) range, (int Start, int Mid, int End) split)
    {
        if (IsStrictlyBetween(split.Start, range.M, split.End))
        {
            Rotate(items, split.Start, range.M, split.End);
        }

        if (IsStrictlyBetween(range.A, split.Start, split.Mid))
        {
            SymMerge(items, less, range.A, split.Start, split.Mid);
        }

        if (IsStrictlyBetween(split.Mid, split.End, range.B))
        {
            SymMerge(items, less, split.Mid, split.End, range.B);
        }
    }

    private static bool IsStrictlyBetween(int low, int value, int high) => low < value && value < high;

    private static void InsertFirst(string[] items, Func<string, string, bool> less, int a, int m, int b)
    {
        int i = m;
        int j = b;
        while (i < j)
        {
            int h = (i + j) >>> 1;
            (i, j) = less(items[h], items[a]) ? (h + 1, j) : (i, h);
        }

        for (int k = a; k < i - 1; k++)
        {
            Swap(items, k, k + 1);
        }
    }

    private static void InsertLast(string[] items, Func<string, string, bool> less, int a, int m)
    {
        int i = a;
        int j = m;
        while (i < j)
        {
            int h = (i + j) >>> 1;
            (i, j) = !less(items[m], items[h]) ? (h + 1, j) : (i, h);
        }

        for (int k = m; k > i; k--)
        {
            Swap(items, k, k - 1);
        }
    }

    private static void Rotate(string[] items, int a, int m, int b)
    {
        int i = m - a;
        int j = b - m;
        while (i != j)
        {
            if (i > j)
            {
                SwapRange(items, m - i, m, j);
                i -= j;
            }
            else
            {
                SwapRange(items, m - i, m + j - i, i);
                j -= i;
            }
        }

        SwapRange(items, m - i, m, i);
    }

    private static void SwapRange(string[] items, int a, int b, int n)
    {
        for (int index = 0; index < n; index++)
        {
            Swap(items, a + index, b + index);
        }
    }

    private static void Swap(string[] items, int first, int second) => (items[first], items[second]) = (items[second], items[first]);
}
