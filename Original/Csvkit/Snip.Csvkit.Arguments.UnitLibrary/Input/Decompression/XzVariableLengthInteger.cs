namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>The xz format's variable-length integers: 7 bits a byte, least significant first, at most 63 bits.</summary>
internal static class XzVariableLengthInteger
{
    private const int MaximumBytes = 9;

    /// <summary>Reads an integer; one longer than it needs to be is bad data.</summary>
    /// <param name="readByte">Reads the next byte.</param>
    internal static long Read(Func<byte> readByte)
    {
        long value = 0;
        for (int index = 0; index < MaximumBytes; index++)
        {
            byte next = readByte();
            value |= (long)(next & 0x7F) << (7 * index);
            if (next < 0x80)
            {
                return next == 0 && index > 0 ? throw CompressedDataErrors.CorruptLzmaData() : value;
            }
        }

        throw CompressedDataErrors.CorruptLzmaData();
    }
}
