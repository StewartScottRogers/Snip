namespace Snip.Csvkit.Agate.Table;

/// <summary>Python's slice stop for <c>sequence[:stop]</c>: a negative stop counts from the end, and both ends are clamped.</summary>
public static class PythonSlice
{
    /// <summary>The number of items <c>sequence[:stop]</c> keeps.</summary>
    /// <param name="stop">The slice's stop.</param>
    /// <param name="count">The sequence's length.</param>
    /// <returns>The kept count, from 0 to <paramref name="count"/>.</returns>
    public static int Stop(long stop, int count) =>
        (int)(stop < 0 ? Math.Max(count + stop, 0) : Math.Min(stop, count));
}
