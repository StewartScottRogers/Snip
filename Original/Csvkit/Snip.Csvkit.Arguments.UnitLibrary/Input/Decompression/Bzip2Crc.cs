namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>bzip2's CRC-32: polynomial 0x04C11DB7, most significant bit first.</summary>
internal static class Bzip2Crc
{
    private static readonly uint[] Table = CreateTable();

    /// <summary>The CRC of <paramref name="bytes"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    internal static uint Compute(ReadOnlySpan<byte> bytes)
    {
        uint crc = uint.MaxValue;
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
