namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>A move-to-front list, as bzip2 codes byte values and selectors.</summary>
internal static class MoveToFront
{
    /// <summary>Moves the value at <paramref name="rank"/> to the front of <paramref name="values"/> and returns it.</summary>
    /// <param name="values">The list, most recent first.</param>
    /// <param name="rank">The value's index.</param>
    internal static byte Take(byte[] values, int rank)
    {
        byte value = values[rank];
        values.AsSpan(0, rank).CopyTo(values.AsSpan(1));
        values[0] = value;
        return value;
    }
}
