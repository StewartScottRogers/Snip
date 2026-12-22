namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// The variable-length integer of <c>fileformat2.html</c> 1.6: big-endian, seven bits a byte while the high bit is set, at
/// most nine bytes, the ninth giving all eight of its bits.
/// </summary>
internal static class SqliteVarint
{
    private const int LongestLength = 9;

    /// <summary>Reads the varint at <paramref name="offset"/> and moves the offset past it.</summary>
    /// <exception cref="Sql.SqlException">The bytes end before the varint does.</exception>
    internal static long Read(ReadOnlySpan<byte> bytes, ref int offset)
    {
        ulong value = 0;
        for (int length = 1; length < LongestLength; length++)
        {
            byte next = Next(bytes, ref offset);
            value = (value << 7) | (next & 0x7FUL);
            if (next < 0x80)
            {
                return (long)value;
            }
        }

        return (long)((value << 8) | Next(bytes, ref offset));
    }

    private static byte Next(ReadOnlySpan<byte> bytes, ref int offset) =>
        offset < bytes.Length ? bytes[offset++] : throw SqliteErrors.Malformed();
}
