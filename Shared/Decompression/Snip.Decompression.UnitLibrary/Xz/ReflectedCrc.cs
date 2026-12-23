namespace Snip.Decompression.Xz;

/// <summary>The two CRCs of the xz format, both least significant bit first.</summary>
internal sealed class ReflectedCrc
{
    /// <summary>CRC-32 (IEEE 802.3), in the low 32 bits.</summary>
    internal static readonly ReflectedCrc Crc32 = new(0xEDB88320, uint.MaxValue);

    /// <summary>CRC-64 (ECMA-182).</summary>
    internal static readonly ReflectedCrc Crc64 = new(0xC96C5795D7870F42, ulong.MaxValue);

    private readonly ulong[] table = new ulong[256];
    private readonly ulong mask;

    private ReflectedCrc(ulong reflectedPolynomial, ulong mask)
    {
        this.mask = mask;
        for (int index = 0; index < table.Length; index++)
        {
            ulong value = (ulong)index;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value >> 1) ^ ((value & 1) * reflectedPolynomial);
            }

            table[index] = value;
        }
    }

    /// <summary>The CRC of some bytes and then <paramref name="bytes"/>.</summary>
    /// <param name="crc">The CRC of the bytes before, 0 for none.</param>
    /// <param name="bytes">The bytes.</param>
    internal ulong Append(ulong crc, ReadOnlySpan<byte> bytes)
    {
        crc ^= mask;
        foreach (byte value in bytes)
        {
            crc = (crc >> 8) ^ table[(byte)crc ^ value];
        }

        return crc ^ mask;
    }
}
