namespace Snip.Miller.Decompression;

/// <summary>The checksum gzip uses. The base class library has it only in a package.</summary>
internal static class Crc32
{
    private const uint Polynomial = 0xEDB88320;

    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(value => OfOneByte((uint)value))];

    /// <summary>Continues a checksum.</summary>
    /// <param name="checksum">The checksum of the bytes before, 0 when there are none.</param>
    /// <param name="data">The next bytes.</param>
    /// <returns>The checksum of all of them.</returns>
    public static uint Append(uint checksum, ReadOnlySpan<byte> data)
    {
        uint remainder = ~checksum;
        foreach (byte value in data)
        {
            remainder = Table[(byte)(remainder ^ value)] ^ (remainder >> 8);
        }

        return ~remainder;
    }

    private static uint OfOneByte(uint value)
    {
        for (int bit = 0; bit < 8; bit++)
        {
            value = (value & 1) == 0 ? value >> 1 : (value >> 1) ^ Polynomial;
        }

        return value;
    }
}
