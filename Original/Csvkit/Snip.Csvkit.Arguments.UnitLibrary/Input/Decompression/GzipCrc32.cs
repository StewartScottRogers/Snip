namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>The CRC-32 a <c>.gz</c> member stores after its body, as Python's <c>zlib.crc32</c> computes it.</summary>
internal static class GzipCrc32
{
    private const uint ReflectedPolynomial = 0xEDB88320;

    private static readonly uint[] Table = CreateTable();

    /// <summary>The CRC of some bytes and then <paramref name="bytes"/>.</summary>
    /// <param name="crc">The CRC of the bytes before, 0 for none.</param>
    /// <param name="bytes">The bytes.</param>
    internal static uint Append(uint crc, ReadOnlySpan<byte> bytes)
    {
        crc = ~crc;
        foreach (byte value in bytes)
        {
            crc = (crc >> 8) ^ Table[(byte)crc ^ value];
        }

        return ~crc;
    }

    private static uint[] CreateTable()
    {
        uint[] table = new uint[256];
        for (uint index = 0; index < table.Length; index++)
        {
            uint value = index;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value >> 1) ^ ((value & 1) * ReflectedPolynomial);
            }

            table[index] = value;
        }

        return table;
    }
}
