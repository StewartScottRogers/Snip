namespace Snip.Diff.Comparison;

/// <summary>Counts the lines two sequences of line numbers have in common at an end.</summary>
internal static class CommonLines
{
    /// <summary>Counts how many lines, going forwards from a line of each, are the same.</summary>
    /// <param name="old">The first sequence, up to where to stop.</param>
    /// <param name="new">The second sequence, up to where to stop.</param>
    /// <param name="x">Where to start in the first; past its end gives 0.</param>
    /// <param name="y">Where to start in the second; past its end gives 0.</param>
    /// <returns>The count.</returns>
    public static int After(ReadOnlySpan<int> old, ReadOnlySpan<int> @new, int x, int y) =>
        x < old.Length && y < @new.Length ? old[x..].CommonPrefixLength(@new[y..]) : 0;

    /// <summary>Counts how many lines, going backwards from the ends of two sequences, are the same.</summary>
    /// <param name="old">The first sequence.</param>
    /// <param name="new">The second sequence.</param>
    /// <returns>The count.</returns>
    public static int AtEnd(ReadOnlySpan<int> old, ReadOnlySpan<int> @new)
    {
        int longest = Math.Min(old.Length, @new.Length);
        int count = 0;
        while (count < longest && old[^(count + 1)] == @new[^(count + 1)])
        {
            count++;
        }

        return count;
    }
}
