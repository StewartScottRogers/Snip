using System.Buffers.Binary;

namespace Snip.Eza.Git.Objects;

/// <summary>A version 2 pack index (.idx): finds an object's offset in its pack by its id.</summary>
internal sealed class PackIndex
{
    private const uint Magic = 0xff744f63;
    private const int FanoutStart = 8;
    private const int NamesStart = FanoutStart + (256 * 4);
    private const int IdLength = 20;
    private const uint LargeOffsetFlag = 0x80000000;

    private readonly byte[] data;
    private readonly int count;

    private PackIndex(byte[] data)
    {
        this.data = data;
        count = ReadFanout(255);
    }

    /// <summary>Loads a version 2 pack index from its bytes.</summary>
    public static PackIndex Load(byte[] data)
    {
        bool isVersion2 = data.Length >= NamesStart
            && BinaryPrimitives.ReadUInt32BigEndian(data) == Magic
            && BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4)) == 2;
        return isVersion2 ? new PackIndex(data) : throw new InvalidDataException("Pack index is not version 2.");
    }

    /// <summary>Returns the pack offset of the object with this 20-byte id, or <see langword="null"/> when the pack does not hold it.</summary>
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

    private int ReadFanout(int index) => (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(FanoutStart + (index * 4)));

    private long ReadOffset(int index)
    {
        int offsetsStart = NamesStart + (count * (IdLength + 4));
        uint offset = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offsetsStart + (index * 4)));
        if ((offset & LargeOffsetFlag) == 0)
        {
            return offset;
        }

        int largeIndex = (int)(offset & ~LargeOffsetFlag);
        return (long)BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(offsetsStart + (count * 4) + (largeIndex * 8)));
    }
}
