namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Looks an object up in a version 2 pack index (<c>objects/pack/pack-*.idx</c>).
/// </summary>
internal static class GitPackIndex
{
    private const uint Signature = 0xFF744F63;
    private const int FanOutStart = 8;
    private const int FanOutEntries = 256;
    private const uint LargeOffsetFlag = 0x80000000;

    /// <summary>Returns the object's offset in the pack, or <see langword="null"/> when the pack does not hold it.</summary>
    public static long? OffsetOf(byte[] index, byte[] objectId)
    {
        GitByteReader header = new(index, 0);
        if (header.ReadUInt32BigEndian() != Signature || header.ReadUInt32BigEndian() != 2)
        {
            throw new InvalidDataException("Not a version 2 Git pack index.");
        }

        int count = FanOut(index, FanOutEntries - 1);
        int position = Find(index, objectId, FanOut(index, objectId[0] - 1), FanOut(index, objectId[0]));
        return position < 0 ? null : Offset(index, count, position);
    }

    private static int FanOut(byte[] index, int slot) =>
        slot < 0 ? 0 : (int)new GitByteReader(index, FanOutStart + (slot * 4)).ReadUInt32BigEndian();

    private static int Find(byte[] index, byte[] objectId, int low, int high)
    {
        int namesStart = FanOutStart + (FanOutEntries * 4);
        while (low < high)
        {
            int middle = low + ((high - low) / 2);
            int order = new GitByteReader(index, namesStart + (middle * GitByteReader.ObjectIdLength))
                .Take(GitByteReader.ObjectIdLength).SequenceCompareTo(objectId);
            if (order == 0)
            {
                return middle;
            }

            (low, high) = order < 0 ? (middle + 1, high) : (low, middle);
        }

        return -1;
    }

    private static long Offset(byte[] index, int count, int position)
    {
        int offsetsStart = FanOutStart + (FanOutEntries * 4) + (count * (GitByteReader.ObjectIdLength + 4));
        uint offset = new GitByteReader(index, offsetsStart + (position * 4)).ReadUInt32BigEndian();
        if ((offset & LargeOffsetFlag) == 0)
        {
            return offset;
        }

        int largeOffsetsStart = offsetsStart + (count * 4);
        return checked((long)new GitByteReader(index, largeOffsetsStart + (int)((offset & ~LargeOffsetFlag) * 8)).ReadUInt64BigEndian());
    }
}
