namespace Snip.Miller.Records;

/// <summary>Sorts as Go's <c>sort.Slice</c>, which every part of Miller that calls it needs step for step: what ties, or compares inconsistently as a NaN does, ends where only that algorithm puts it (ADR-0103).</summary>
public static class GoSliceSort
{
    /// <summary>Sorts <paramref name="items"/> in place as Go's <c>sort.Slice(items, less)</c> does.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="items">The elements.</param>
    /// <param name="less">Whether the first element sorts before the second.</param>
    /// <param name="cancellation">Stops the sort, which looks at it at every comparison and leaves the elements in some order between.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    public static void Sort<T>(IList<T> items, Func<T, T, bool> less, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(less);
        GoSliceSorter<T>.Sort(items, less, cancellation);
    }
}
