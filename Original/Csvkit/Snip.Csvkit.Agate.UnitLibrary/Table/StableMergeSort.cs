namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// A stable merge sort that lets an exception from the comparison through unchanged, unlike
/// <see cref="Array.Sort{T}(T[], Comparison{T})"/> (unstable, and wrapping it in <see cref="InvalidOperationException"/>).
/// </summary>
public static class StableMergeSort
{
    /// <summary>Sorts a copy of <paramref name="items"/>; equal items keep their order.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="comparison">The order.</param>
    /// <returns>The sorted items.</returns>
    public static T[] Sort<T>(IReadOnlyList<T> items, Comparison<T> comparison)
    {
        if (items.Count <= 1)
        {
            return [.. items];
        }

        int middle = items.Count / 2;
        T[] left = Sort([.. items.Take(middle)], comparison);
        T[] right = Sort([.. items.Skip(middle)], comparison);
        return Merge(left, right, comparison);
    }

    private static T[] Merge<T>(T[] left, T[] right, Comparison<T> comparison)
    {
        T[] merged = new T[left.Length + right.Length];
        int leftIndex = 0;
        int rightIndex = 0;
        for (int index = 0; index < merged.Length; index++)
        {
            bool takeLeft = rightIndex == right.Length || (leftIndex < left.Length && comparison(right[rightIndex], left[leftIndex]) >= 0);
            merged[index] = takeLeft ? left[leftIndex++] : right[rightIndex++];
        }

        return merged;
    }
}
