namespace Snip.Gdu.Storage.Badger;

/// <summary>Decodes Snappy's block format (format_description.txt of google/snappy), which badger compresses a table's blocks with.</summary>
internal static class SnappyBlock
{
    // An element of 3 bytes writes at most 64, so more than this is a lie about the length.
    private const long MostPerByte = 22;

    // badger's blocks are a few KiB, or one large record; this is far above both and within one array.
    private const ulong LongestBlock = 1UL << 28;

    /// <summary>Decodes a block.</summary>
    /// <exception cref="BadgerCorruptException">The block is malformed, or its length exceeds what the budget leaves.</exception>
    public static byte[] Decode(ReadOnlySpan<byte> input, BadgerBudget budget)
    {
        int at = 0;
        if (!ByteReading.TryReadVarint(input, ref at, out ulong length) || length > Math.Min(LongestBlock, (ulong)(input.Length * MostPerByte)))
        {
            throw new BadgerCorruptException("snappy: corrupt input");
        }

        budget.Charge((long)length);
        byte[] output = new byte[length];
        int written = 0;
        while (at < input.Length)
        {
            byte tag = input[at++];
            if ((tag & 3) == 0)
            {
                CopyLiteral(input, ref at, tag >> 2, output, ref written);
            }
            else
            {
                CopyEarlier(input, ref at, tag, output, ref written);
            }
        }

        return written == output.Length ? output : throw new BadgerCorruptException("snappy: corrupt input");
    }

    private static void CopyLiteral(ReadOnlySpan<byte> input, ref int at, int marker, byte[] output, ref int written)
    {
        // Up to 59 is the length less one; above that the marker says how many bytes hold it.
        long length = marker < 60 ? marker + 1L : (long)LittleEndian(input, ref at, marker - 59) + 1;
        if (length > input.Length - at || length > output.Length - written)
        {
            throw new BadgerCorruptException("snappy: corrupt input");
        }

        input.Slice(at, (int)length).CopyTo(output.AsSpan(written));
        at += (int)length;
        written += (int)length;
    }

    private static void CopyEarlier(ReadOnlySpan<byte> input, ref int at, byte tag, byte[] output, ref int written)
    {
        (int length, ulong back) = ReadCopy(input, ref at, tag);
        if (back == 0 || back > (ulong)written || length > output.Length - written)
        {
            throw new BadgerCorruptException("snappy: corrupt input");
        }

        // A byte at a time: the copy may overlap what it writes.
        for (int index = 0; index < length; index++, written++)
        {
            output[written] = output[written - (int)back];
        }
    }

    // How much to copy and from how far back; the tag says in which of three forms they are written.
    private static (int Length, ulong Back) ReadCopy(ReadOnlySpan<byte> input, ref int at, byte tag) => (tag & 3) switch
    {
        1 => (4 + (tag >> 2 & 7), (ulong)(tag >> 5) << 8 | LittleEndian(input, ref at, 1)),
        2 => (1 + (tag >> 2), LittleEndian(input, ref at, 2)),
        _ => (1 + (tag >> 2), LittleEndian(input, ref at, 4)),
    };

    private static ulong LittleEndian(ReadOnlySpan<byte> input, ref int at, int width)
    {
        if (width > input.Length - at)
        {
            throw new BadgerCorruptException("snappy: corrupt input");
        }

        ulong value = 0;
        for (int index = 0; index < width; index++)
        {
            value |= (ulong)input[at++] << (8 * index);
        }

        return value;
    }
}
