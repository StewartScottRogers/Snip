namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>Writes the variable-length integer of <c>fileformat2.html</c> 1.6 that <see cref="Reading.SqliteVarint"/> reads.</summary>
internal static class SqliteVarintEncoder
{
    private const int LongestLength = 9;

    /// <summary>The shortest varint of a value: 1 to 9 bytes.</summary>
    internal static byte[] Encode(long value)
    {
        ulong bits = (ulong)value;
        Span<byte> bytes = stackalloc byte[LongestLength];
        int start = LongestLength - 1;

        // 8 bytes of 7 bits hold 56. A ninth gives all eight of its bits, and then every byte before it is there, zero or not.
        bool isLongest = bits >> 56 != 0;
        bytes[start] = isLongest ? (byte)bits : (byte)(bits & 0x7F);
        bits >>= isLongest ? 8 : 7;
        while (isLongest ? start > 0 : bits != 0)
        {
            bytes[--start] = (byte)(0x80 | (bits & 0x7F));
            bits >>= 7;
        }

        return bytes[start..].ToArray();
    }
}
