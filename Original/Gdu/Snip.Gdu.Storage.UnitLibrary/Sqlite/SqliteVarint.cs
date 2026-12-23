namespace Snip.Gdu.Storage.Sqlite;

/// <summary>SQLite's variable-length integers: big-endian groups of 7 bits, and 8 in a ninth byte.</summary>
internal static class SqliteVarint
{
    private const int LongestLength = 9;

    /// <summary>Encodes a value; a negative one takes 9 bytes.</summary>
    /// <param name="value">The value.</param>
    public static byte[] Encode(long value)
    {
        ulong bits = (ulong)value;
        if (bits >> 56 != 0)
        {
            return [.. Enumerable.Range(0, LongestLength - 1).Select(index => (byte)((bits >> (57 - (7 * index))) | 0x80)), (byte)bits];
        }

        List<byte> bytes = [(byte)(bits & 0x7F)];
        while ((bits >>= 7) != 0)
        {
            bytes.Insert(0, (byte)(bits | 0x80));
        }

        return [.. bytes];
    }

    /// <summary>Decodes the value at an offset and moves the offset past it.</summary>
    /// <param name="bytes">The bytes it is in.</param>
    /// <param name="offset">Where it starts.</param>
    /// <exception cref="SqliteCorruptException">It runs past the end.</exception>
    public static long Read(ReadOnlySpan<byte> bytes, ref int offset)
    {
        long value = 0;
        for (int index = 0; index < LongestLength; index++)
        {
            byte next = offset < bytes.Length ? bytes[offset++] : throw new SqliteCorruptException();
            if (index == LongestLength - 1)
            {
                return (value << 8) | next;
            }

            value = (value << 7) | (uint)(next & 0x7F);
            if (next < 0x80)
            {
                break;
            }
        }

        return value;
    }
}
