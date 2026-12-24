namespace Snip.Eza.Git.Objects;

/// <summary>Applies a git delta (from an OFS_DELTA or REF_DELTA pack entry) to its base object's content.</summary>
internal static class GitDeltaApplier
{
    private const int CopyFlag = 0x80;
    private const int DefaultCopySize = 0x10000;
    private const int MaximumSizeShift = 56;

    /// <summary>Rebuilds the target content from <paramref name="source"/> and the delta's copy and insert instructions.</summary>
    /// <exception cref="InvalidDataException">The delta is malformed or was not made for this base.</exception>
    public static byte[] Apply(byte[] source, byte[] delta)
    {
        int position = 0;
        if (ReadSize(delta, ref position) != source.Length)
        {
            throw new InvalidDataException("Delta's base size does not match its base object.");
        }

        long targetSize = ReadSize(delta, ref position);
        if (targetSize > GitObjectInflater.MaximumLength)
        {
            throw new InvalidDataException($"Delta claims to make {targetSize} bytes.");
        }

        byte[] target = new byte[targetSize];
        int written = 0;
        while (position < delta.Length)
        {
            byte command = delta[position++];
            written += (command & CopyFlag) != 0
                ? Copy(source, delta, ref position, command, target.AsSpan(written))
                : Insert(delta, ref position, command, target.AsSpan(written));
        }

        return written == target.Length
            ? target
            : throw new InvalidDataException("Delta wrote fewer bytes than its target size.");
    }

    private static byte ReadByte(byte[] delta, ref int position) =>
        position < delta.Length ? delta[position++] : throw new InvalidDataException("Delta is cut short.");

    private static long ReadSize(byte[] delta, ref int position)
    {
        long size = 0;
        int shift = 0;
        byte current;
        do
        {
            current = ReadByte(delta, ref position);
            size |= (long)(current & 0x7f) << shift;
            shift += 7;
        }
        while ((current & 0x80) != 0 && shift < MaximumSizeShift);

        return size;
    }

    private static int Copy(byte[] source, byte[] delta, ref int position, byte command, Span<byte> target)
    {
        long offset = ReadSparse(delta, ref position, command, 0, 4);
        int size = (int)ReadSparse(delta, ref position, command, 4, 3);
        size = size == 0 ? DefaultCopySize : size;
        CopyWithin(source, offset, size, target);
        return size;
    }

    private static long ReadSparse(byte[] delta, ref int position, byte command, int firstBit, int byteCount)
    {
        long value = 0;
        for (int index = 0; index < byteCount; index++)
        {
            if ((command & (1 << (firstBit + index))) != 0)
            {
                value |= (long)ReadByte(delta, ref position) << (8 * index);
            }
        }

        return value;
    }

    private static int Insert(byte[] delta, ref int position, byte command, Span<byte> target)
    {
        if (command == 0)
        {
            throw new InvalidDataException("Delta holds the reserved instruction 0.");
        }

        CopyWithin(delta, position, command, target);
        position += command;
        return command;
    }

    private static void CopyWithin(byte[] from, long offset, int size, Span<byte> target)
    {
        if (offset + size > from.Length || size > target.Length)
        {
            throw new InvalidDataException("Delta copies bytes from outside its base or past its target.");
        }

        from.AsSpan((int)offset, size).CopyTo(target);
    }
}
