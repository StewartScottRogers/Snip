namespace Snip.Decompression.Bzip2;

/// <summary>bzip2's CRC-32: polynomial 0x04C11DB7, most significant bit first.</summary>
internal static class Bzip2Crc
{
    private static readonly uint[] Table = CreateTable();

    /// <summary>The CRC of some bytes and then <paramref name="bytes"/>.</summary>
    /// <param name="crc">The CRC of the bytes before, 0 for none.</param>
    /// <param name="bytes">The bytes.</param>
    internal static uint Append(uint crc, ReadOnlySpan<byte> bytes)
    {
        crc = ~crc;
        foreach (byte value in bytes)
        {
            crc = (crc << 8) ^ Table[(crc >> 24) ^ value];
        }

        return ~crc;
    }

    private static uint[] CreateTable()
    {
        uint[] table = new uint[256];
        for (uint index = 0; index < table.Length; index++)
        {
            uint value = index << 24;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value << 1) ^ ((value >> 31) * 0x04C11DB7u);
            }

            table[index] = value;
        }

        return table;
    }
}
