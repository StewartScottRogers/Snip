namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Applies a pack's delta (copy and insert instructions) to its base object's content.
/// </summary>
internal static class GitDelta
{
    private const int CopyFlag = 0x80;
    private const int DefaultCopySize = 0x10000;

    /// <summary>Builds the target content from a base and a delta.</summary>
    public static byte[] Apply(byte[] source, byte[] delta)
    {
        GitByteReader reader = new(delta, 0);
        long sourceSize = reader.ReadSizeVarint();
        long targetSize = reader.ReadSizeVarint();
        if (sourceSize != source.Length)
        {
            throw new InvalidDataException("A delta's base size does not match its base.");
        }

        using MemoryStream target = new();
        while (!reader.AtEnd)
        {
            ApplyInstruction(reader, source, target);
        }

        return target.Length == targetSize ? target.ToArray() : throw new InvalidDataException("A delta's result size does not match.");
    }

    private static void ApplyInstruction(GitByteReader reader, byte[] source, MemoryStream target)
    {
        byte instruction = reader.ReadByte();
        if ((instruction & CopyFlag) != 0)
        {
            Copy(instruction, reader, source, target);
        }
        else if (instruction != 0)
        {
            target.Write(reader.Take(instruction));
        }
        else
        {
            throw new InvalidDataException("A delta holds the reserved instruction 0.");
        }
    }

    private static void Copy(byte instruction, GitByteReader reader, byte[] source, MemoryStream target)
    {
        long offset = ReadLittleEndianFields(instruction, 0, 4, reader);
        long size = ReadLittleEndianFields(instruction, 4, 3, reader);
        size = size == 0 ? DefaultCopySize : size;
        if (offset + size > source.Length)
        {
            throw new InvalidDataException("A delta copies past the end of its base.");
        }

        target.Write(source, (int)offset, (int)size);
    }

    private static long ReadLittleEndianFields(byte instruction, int firstBit, int count, GitByteReader reader)
    {
        long value = 0;
        for (int field = 0; field < count; field++)
        {
            if ((instruction & (1 << (firstBit + field))) != 0)
            {
                value |= (long)reader.ReadByte() << (8 * field);
            }
        }

        return value;
    }
}
