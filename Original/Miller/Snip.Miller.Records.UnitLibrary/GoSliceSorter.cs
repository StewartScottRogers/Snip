using System.Numerics;

namespace Snip.Miller.Records;

/// <summary>
/// Go's <c>sort.Slice</c> as of Go 1.24 (<c>src/sort/zsortfunc.go</c>, BSD-3-Clause): pattern-defeating
/// quicksort, which Miller calls to sort arrays, maps and the values of percentiles. It is not stable, so equal elements end in the order Go
/// leaves them; porting it step for step keeps that order, and the calls to a function literal, Miller's.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal sealed class GoSliceSorter<T>
{
    private const int MaxInsertion = 12;
    private const int ShortestNinther = 50;
    private const int MaxSwaps = 4 * 3;
    private const int MaxSteps = 5;
    private const int ShortestShifting = 50;

    private readonly IList<T> items;
    private readonly Func<T, T, bool> less;
    private readonly CancellationToken cancellation;

    private GoSliceSorter(IList<T> items, Func<T, T, bool> less, CancellationToken cancellation)
    {
        this.items = items;
        this.less = less;
        this.cancellation = cancellation;
    }

    private enum SortedHint
    {
        Unknown,
        Increasing,
        Decreasing,
    }

    /// <summary>Sorts <paramref name="items"/> in place as Go's <c>sort.Slice(items, less)</c> does.</summary>
    /// <param name="items">The elements.</param>
    /// <param name="less">Whether the first element sorts before the second.</param>
    /// <param name="cancellation">Stops the sort.</param>
    public static void Sort(IList<T> items, Func<T, T, bool> less, CancellationToken cancellation) =>
        Sort(items, less, BitLength(items.Count), cancellation);

    /// <summary>Sorts with an explicit depth limit, as <c>pdqsort_func</c> takes it; at 0 it falls back to heapsort.</summary>
    /// <param name="items">The elements.</param>
    /// <param name="less">Whether the first element sorts before the second.</param>
    /// <param name="limit">The number of unbalanced partitions allowed before heapsort.</param>
    /// <param name="cancellation">Stops the sort.</param>
    internal static void Sort(IList<T> items, Func<T, T, bool> less, int limit, CancellationToken cancellation) =>
        new GoSliceSorter<T>(items, less, cancellation).PatternDefeatingQuickSort(0, items.Count, limit);

    private static int BitLength(int value) => 64 - BitOperations.LeadingZeroCount((ulong)value);

    private bool Less(int i, int j)
    {
        this.cancellation.ThrowIfCancellationRequested();
        return this.less(this.items[i], this.items[j]);
    }

    private void Swap(int i, int j) => (this.items[i], this.items[j]) = (this.items[j], this.items[i]);

    private void PatternDefeatingQuickSort(int a, int b, int limit)
    {
        bool wasBalanced = true;
        bool wasPartitioned = true;
        while (true)
        {
            if (this.TryFinishWithoutPartitioning(a, b, limit))
            {
                return;
            }

            limit = this.BreakPatternsUnlessBalanced(a, b, limit, wasBalanced);
            (int pivot, bool increasing) = this.ChooseOrientedPivot(a, b);
            if (this.IsSortedByPartialInsertion(a, b, wasBalanced && wasPartitioned, increasing))
            {
                return;
            }

            if (a > 0 && !this.Less(a - 1, pivot))
            {
                a = this.PartitionEqual(a, b, pivot);
                continue;
            }

            (int mid, wasPartitioned) = this.Partition(a, b, pivot);
            (a, b, wasBalanced) = this.SortSmallerSide(a, b, mid, limit);
        }
    }

    private int BreakPatternsUnlessBalanced(int a, int b, int limit, bool wasBalanced)
    {
        if (wasBalanced)
        {
            return limit;
        }

        this.BreakPatterns(a, b);
        return limit - 1;
    }

    private bool IsSortedByPartialInsertion(int a, int b, bool wasBalancedAndPartitioned, bool increasing) =>
        wasBalancedAndPartitioned && increasing && this.PartialInsertionSort(a, b);

    private bool TryFinishWithoutPartitioning(int a, int b, int limit)
    {
        if (b - a <= MaxInsertion)
        {
            this.InsertionSort(a, b);
            return true;
        }

        if (limit == 0)
        {
            this.HeapSort(a, b);
            return true;
        }

        return false;
    }

    private (int A, int B, bool WasBalanced) SortSmallerSide(int a, int b, int mid, int limit)
    {
        int leftLength = mid - a;
        int rightLength = b - mid;
        int balanceThreshold = (b - a) / 8;
        if (leftLength < rightLength)
        {
            this.PatternDefeatingQuickSort(a, mid, limit);
            return (mid + 1, b, leftLength >= balanceThreshold);
        }

        this.PatternDefeatingQuickSort(mid + 1, b, limit);
        return (a, mid, rightLength >= balanceThreshold);
    }

    private void InsertionSort(int a, int b)
    {
        for (int i = a + 1; i < b; i++)
        {
            for (int j = i; j > a && this.Less(j, j - 1); j--)
            {
                this.Swap(j, j - 1);
            }
        }
    }

    private void SiftDown(int lo, int hi, int first)
    {
        int root = lo;
        while (true)
        {
            int child = (2 * root) + 1;
            if (child >= hi)
            {
                return;
            }

            if (child + 1 < hi && this.Less(first + child, first + child + 1))
            {
                child++;
            }

            if (!this.Less(first + root, first + child))
            {
                return;
            }

            this.Swap(first + root, first + child);
            root = child;
        }
    }

    private void HeapSort(int a, int b)
    {
        int first = a;
        int hi = b - a;
        for (int i = (hi - 1) / 2; i >= 0; i--)
        {
            this.SiftDown(i, hi, first);
        }

        for (int i = hi - 1; i >= 0; i--)
        {
            this.Swap(first, first + i);
            this.SiftDown(0, i, first);
        }
    }

    private (int NewPivot, bool AlreadyPartitioned) Partition(int a, int b, int pivot)
    {
        this.Swap(a, pivot);
        int i = a + 1;
        int j = b - 1;
        (i, j) = this.SkipPartitioned(a, i, j);
        if (i > j)
        {
            this.Swap(j, a);
            return (j, true);
        }

        while (i <= j)
        {
            this.Swap(i, j);
            (i, j) = this.SkipPartitioned(a, i + 1, j - 1);
        }

        this.Swap(j, a);
        return (j, false);
    }

    private (int I, int J) SkipPartitioned(int a, int i, int j)
    {
        while (i <= j && this.Less(i, a))
        {
            i++;
        }

        while (i <= j && !this.Less(j, a))
        {
            j--;
        }

        return (i, j);
    }

    private int PartitionEqual(int a, int b, int pivot)
    {
        this.Swap(a, pivot);
        int i = a + 1;
        int j = b - 1;
        while (true)
        {
            while (i <= j && !this.Less(a, i))
            {
                i++;
            }

            while (i <= j && this.Less(a, j))
            {
                j--;
            }

            if (i > j)
            {
                return i;
            }

            this.Swap(i, j);
            i++;
            j--;
        }
    }

    private bool PartialInsertionSort(int a, int b)
    {
        int i = a + 1;
        for (int step = 0; step < MaxSteps; step++)
        {
            while (i < b && !this.Less(i, i - 1))
            {
                i++;
            }

            if (i == b)
            {
                return true;
            }

            if (b - a < ShortestShifting)
            {
                return false;
            }

            this.ShiftAround(a, b, i);
        }

        return false;
    }

    private void ShiftAround(int a, int b, int i)
    {
        this.Swap(i, i - 1);
        if (i - a >= 2)
        {
            this.ShiftSmallerLeft(i - 1);
        }

        if (b - i >= 2)
        {
            this.ShiftGreaterRight(i + 1, b);
        }
    }

    private void ShiftSmallerLeft(int start)
    {
        for (int j = start; j >= 1 && this.Less(j, j - 1); j--)
        {
            this.Swap(j, j - 1);
        }
    }

    private void ShiftGreaterRight(int start, int b)
    {
        for (int j = start; j < b && this.Less(j, j - 1); j++)
        {
            this.Swap(j, j - 1);
        }
    }

    private void BreakPatterns(int a, int b)
    {
        int length = b - a;
        ulong random = (ulong)length;
        ulong modulus = 1UL << BitLength(length);
        for (int index = a + ((length / 4) * 2) - 1; index <= a + ((length / 4) * 2) + 1; index++)
        {
            random ^= random << 13;
            random ^= random >> 7;
            random ^= random << 17;
            int other = (int)(random & (modulus - 1));
            if (other >= length)
            {
                other -= length;
            }

            this.Swap(index, a + other);
        }
    }

    private (int Pivot, bool Increasing) ChooseOrientedPivot(int a, int b)
    {
        (int pivot, SortedHint hint) = this.ChoosePivot(a, b);
        if (hint == SortedHint.Decreasing)
        {
            this.ReverseRange(a, b);
            return ((b - 1) - (pivot - a), true);
        }

        return (pivot, hint == SortedHint.Increasing);
    }

    private (int Pivot, SortedHint Hint) ChoosePivot(int a, int b)
    {
        int length = b - a;
        int swaps = 0;
        int i = a + (length / 4 * 1);
        int j = a + (length / 4 * 2);
        int k = a + (length / 4 * 3);
        if (length >= ShortestNinther)
        {
            i = this.MedianAdjacent(i, ref swaps);
            j = this.MedianAdjacent(j, ref swaps);
            k = this.MedianAdjacent(k, ref swaps);
        }

        j = this.Median(i, j, k, ref swaps);
        SortedHint hint = swaps switch
        {
            0 => SortedHint.Increasing,
            MaxSwaps => SortedHint.Decreasing,
            _ => SortedHint.Unknown,
        };
        return (j, hint);
    }

    private (int Low, int High) Order2(int a, int b, ref int swaps)
    {
        if (this.Less(b, a))
        {
            swaps++;
            return (b, a);
        }

        return (a, b);
    }

    private int Median(int a, int b, int c, ref int swaps)
    {
        (a, b) = this.Order2(a, b, ref swaps);
        (b, c) = this.Order2(b, c, ref swaps);
        (_, b) = this.Order2(a, b, ref swaps);
        return b;
    }

    private int MedianAdjacent(int a, ref int swaps) => this.Median(a - 1, a, a + 1, ref swaps);

    private void ReverseRange(int a, int b)
    {
        for (int i = a, j = b - 1; i < j; i++, j--)
        {
            this.Swap(i, j);
        }
    }
}
