using System.Buffers.Binary;

namespace Snip.Eza.Git.Objects;

/// <summary>A version 2 pack index (.idx): finds an object's offset in its pack by its id.</summary>
internal sealed class PackIndex
{
    private const uint Magic = 0xff744f63;
    private const int FanoutStart = 8;
    private const int NamesStart = FanoutStart + (256 * 4);
    private const int IdLength = 20;
    private const int TrailerLength = 2 * IdLength;

    // Each object has its id, a checksum and an offset.
    private const int BytesPerObject = IdLength + 4 + 4;
    private const uint LargeOffsetFlag = 0x80000000;

    private readonly byte[] data;

    private PackIndex(byte[] data)
    {
        this.data = data;
        Count = ReadFanout(255);
    }

    /// <summary>Gets the number of objects in the pack.</summary>
    public int Count { get; }

    /// <summary>Gets the checksum at the end of the pack this index was made for.</summary>
    public ReadOnlySpan<byte> PackChecksum => data.AsSpan(data.Length - TrailerLength, IdLength);

    /// <summary>Loads a version 2 pack index from its bytes.</summary>
    /// <exception cref="InvalidDataException">The bytes are no such index, or are too few for the objects it claims.</exception>
    public static PackIndex Load(byte[] data)
    {
        bool isVersion2 = data.Length >= NamesStart + TrailerLength
            && BinaryPrimitives.ReadUInt32BigEndian(data) == Magic
            && BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4)) == 2
            && HoldsItsObjects(data);
        return isVersion2 ? new PackIndex(data) : throw new InvalidDataException("Pack index is not a whole one of version 2.");
    }

    /// <summary>Returns the pack offset of the object with this 20-byte id, or <see langword="null"/> when the pack does not hold it.</summary>
    /// <exception cref="InvalidDataException">The offset stands outside the index.</exception>
    public long? FindOffset(ReadOnlySpan<byte> id)
    {
        int low = id[0] == 0 ? 0 : ReadFanout(id[0] - 1);
        int high = ReadFanout(id[0]) - 1;
        while (low <= high)
        {
            int middle = (low + high) >>> 1;
            int comparison = data.AsSpan(NamesStart + (middle * IdLength), IdLength).SequenceCompareTo(id);
            if (comparison == 0)
            {
                return ReadOffset(middle);
            }

            (low, high) = comparison < 0 ? (middle + 1, high) : (low, middle - 1);
        }

        return null;
    }

    // The counts never fall from one first byte to the next, so the last bounds every search.
    private static bool HoldsItsObjects(byte[] data)
    {
        uint previous = 0;
        for (int bucket = 0; bucket < 256; bucket++)
        {
            uint count = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(FanoutStart + (bucket * 4)));
            if (count < previous)
            {
                return false;
            }

            previous = count;
        }

        return NamesStart + ((long)previous * BytesPerObject) + TrailerLength <= data.Length;
    }

    private int ReadFanout(int index) => (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(FanoutStart + (index * 4)));

    private long ReadOffset(int index)
    {
        int offsetsStart = NamesStart + (Count * (IdLength + 4));
        uint offset = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offsetsStart + (index * 4)));
        if ((offset & LargeOffsetFlag) == 0)
        {
            return offset;
        }

        long largeStart = offsetsStart + (Count * 4L) + ((offset & ~LargeOffsetFlag) * 8L);
        return largeStart + 8 <= data.Length - TrailerLength
            ? (long)BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan((int)largeStart))
            : throw new InvalidDataException("A large pack offset stands outside the index.");
    }
}
