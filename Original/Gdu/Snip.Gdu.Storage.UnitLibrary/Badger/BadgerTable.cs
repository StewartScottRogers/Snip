namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// A table file of badger's (<c>.sst</c>): blocks of entries, then an index of the blocks in FlatBuffers' format with its
/// checksum. A block is its entries, their offsets and their count, and a checksum, compressed as one.
/// </summary>
internal static class BadgerTable
{
    private const int EntryHeaderLength = 4;

    /// <summary>Reads every entry of a table.</summary>
    /// <param name="table">The file.</param>
    /// <param name="compressed">Whether its blocks are compressed with Snappy, as the manifest says.</param>
    /// <param name="budget">What may still be allocated.</param>
    /// <exception cref="BadgerCorruptException">The table is malformed.</exception>
    public static IEnumerable<BadgerEntry> Read(ReadOnlyMemory<byte> table, bool compressed, BadgerBudget budget)
    {
        ReadOnlyMemory<byte> index = ReadChecked(table, table.Length);
        foreach ((long offset, long length) in Blocks(index))
        {
            ReadOnlyMemory<byte> stored = ByteReading.Slice(table, offset, length);
            ReadOnlyMemory<byte> block = compressed ? SnappyBlock.Decode(stored.Span, budget) : stored;
            foreach (BadgerEntry entry in ReadBlock(block, budget))
            {
                yield return entry;
            }
        }
    }

    // What ends at `end` with its length, then a checksum of it and the checksum's length.
    private static ReadOnlyMemory<byte> ReadChecked(ReadOnlyMemory<byte> data, long end)
    {
        uint checksumLength = ByteReading.BigEndian32(data, end - 4);
        long checksumStart = end - 4 - checksumLength;
        ReadOnlyMemory<byte> checksum = ByteReading.Slice(data, checksumStart, checksumLength);
        uint length = ByteReading.BigEndian32(data, checksumStart - 4);
        ReadOnlyMemory<byte> content = ByteReading.Slice(data, checksumStart - 4 - length, length);
        Verify(content, checksum);
        return content;
    }

    private static void Verify(ReadOnlyMemory<byte> content, ReadOnlyMemory<byte> checksum)
    {
        ulong algorithm = 0;
        ulong sum = 0;
        foreach (ProtoField field in ProtoMessage.Read(checksum))
        {
            (algorithm, sum) = field.Number switch
            {
                1 => (field.Value, sum),
                2 => (algorithm, field.Value),
                _ => (algorithm, sum),
            };
        }

        if (algorithm != 0 || ByteReading.Crc32C(content.Span) != sum)
        {
            throw new BadgerCorruptException("checksum mismatch in a table");
        }
    }

    // The index's root table: its first field is the vector of the blocks, each a table of a first key, an offset and a length.
    private static IEnumerable<(long Offset, long Length)> Blocks(ReadOnlyMemory<byte> index)
    {
        long root = ByteReading.LittleEndian32(index, 0);
        long vectorField = FieldAt(index, root, 0) ?? throw new BadgerCorruptException("a table has no blocks");
        long vector = vectorField + ByteReading.LittleEndian32(index, vectorField);
        uint count = ByteReading.LittleEndian32(index, vector);
        if (count > index.Length / sizeof(uint))
        {
            throw new BadgerCorruptException();
        }

        for (uint block = 0; block < count; block++)
        {
            long element = vector + 4 + (block * 4L);
            long offsets = element + ByteReading.LittleEndian32(index, element);
            yield return (NumberAt(index, offsets, 1), NumberAt(index, offsets, 2));
        }
    }

    // A FlatBuffers table begins with the distance back to the list of where its fields are, 0 for one left out.
    private static long? FieldAt(ReadOnlyMemory<byte> buffer, long table, int field)
    {
        long layout = table - (int)ByteReading.LittleEndian32(buffer, table);
        int slot = 4 + (field * 2);
        if (slot >= ByteReading.LittleEndian16(buffer, layout))
        {
            return null;
        }

        ushort within = ByteReading.LittleEndian16(buffer, layout + slot);
        return within == 0 ? null : table + within;
    }

    private static long NumberAt(ReadOnlyMemory<byte> buffer, long table, int field) =>
        FieldAt(buffer, table, field) is long at ? ByteReading.LittleEndian32(buffer, at) : 0;

    private static IEnumerable<BadgerEntry> ReadBlock(ReadOnlyMemory<byte> block, BadgerBudget budget)
    {
        // From the end: the checksum's length, the checksum, the count of entries, then each entry's offset.
        uint checksumLength = ByteReading.BigEndian32(block, block.Length - 4L);
        long countEnd = block.Length - 4L - checksumLength;
        Verify(ByteReading.Slice(block, 0, countEnd), ByteReading.Slice(block, countEnd, checksumLength));
        uint count = ByteReading.BigEndian32(block, countEnd - 4);
        long offsetsStart = countEnd - 4 - (count * 4L);
        ReadOnlyMemory<byte> offsets = ByteReading.Slice(block, offsetsStart, count * 4L);
        ReadOnlyMemory<byte> entries = ByteReading.Slice(block, 0, offsetsStart);
        ReadOnlyMemory<byte> baseKey = default;
        for (int index = 0; index < count; index++)
        {
            long start = ByteReading.LittleEndian32(offsets, index * 4L);
            long end = index + 1 < count ? ByteReading.LittleEndian32(offsets, (index + 1) * 4L) : entries.Length;
            ReadOnlyMemory<byte> entry = ByteReading.Slice(entries, start, end - start);
            ushort shared = ByteReading.LittleEndian16(entry, 0);
            ushort own = ByteReading.LittleEndian16(entry, 2);
            ReadOnlyMemory<byte> difference = ByteReading.Slice(entry, EntryHeaderLength, own);
            if (index == 0)
            {
                baseKey = difference;
            }

            yield return EntryOf(Join(ByteReading.Slice(baseKey, 0, shared), difference, budget), entry[(EntryHeaderLength + own)..]);
        }
    }

    private static byte[] Join(ReadOnlyMemory<byte> shared, ReadOnlyMemory<byte> difference, BadgerBudget budget)
    {
        budget.Charge(shared.Length + difference.Length);
        return [.. shared.Span, .. difference.Span];
    }

    // The value of a table's entry: its bits, the user's bits, when it expires, then its bytes.
    private static BadgerEntry EntryOf(byte[] key, ReadOnlyMemory<byte> value)
    {
        int at = 2;
        return ByteReading.TryReadVarint(value.Span, ref at, out _)
            ? new BadgerEntry(key, value.Span[0], value[at..])
            : throw new BadgerCorruptException();
    }
}
