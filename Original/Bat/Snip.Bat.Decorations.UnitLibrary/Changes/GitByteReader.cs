using System.Buffers.Binary;

namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads Git's binary formats (index, pack index, pack, delta) from a byte array, failing with
/// <see cref="InvalidDataException"/> when the data ends early.
/// </summary>
internal sealed class GitByteReader(byte[] bytes, int position)
{
    /// <summary>The length of a SHA-1 object name in bytes.</summary>
    public const int ObjectIdLength = 20;

    /// <summary>Gets or sets the offset of the next byte to read.</summary>
    public int Position { get; set; } = position;

    /// <summary>Gets whether every byte has been read.</summary>
    public bool AtEnd => Position >= bytes.Length;

    public byte ReadByte()
    {
        Require(1);
        return bytes[Position++];
    }

    public ushort ReadUInt16BigEndian() => BinaryPrimitives.ReadUInt16BigEndian(Take(2));

    public uint ReadUInt32BigEndian() => BinaryPrimitives.ReadUInt32BigEndian(Take(4));

    public ulong ReadUInt64BigEndian() => BinaryPrimitives.ReadUInt64BigEndian(Take(8));

    public string ReadObjectId() => Convert.ToHexStringLower(Take(ObjectIdLength));

    public ReadOnlySpan<byte> Take(int count)
    {
        Require(count);
        ReadOnlySpan<byte> span = bytes.AsSpan(Position, count);
        Position += count;
        return span;
    }

    /// <summary>Reads up to, and past, the next NUL byte.</summary>
    public ReadOnlySpan<byte> ReadNulTerminated()
    {
        int end = Array.IndexOf(bytes, (byte)0, Position);
        if (end < 0)
        {
            throw new InvalidDataException("A Git name has no terminating NUL.");
        }

        ReadOnlySpan<byte> span = bytes.AsSpan(Position, end - Position);
        Position = end + 1;
        return span;
    }

    /// <summary>Reads the big-endian varint of an index v4 path prefix and a pack's offset delta.</summary>
    public long ReadOffsetVarint()
    {
        byte next = ReadByte();
        long value = next & 0x7F;
        while ((next & 0x80) != 0)
        {
            next = ReadByte();
            value = checked(((value + 1) << 7) | (long)(next & 0x7F));
        }

        return value;
    }

    /// <summary>Reads the little-endian base-128 size at the start of a delta.</summary>
    public long ReadSizeVarint()
    {
        long value = 0;
        int shift = 0;
        byte next;
        do
        {
            next = ReadByte();
            value |= (long)(next & 0x7F) << shift;
            shift += 7;
        }
        while ((next & 0x80) != 0);

        return value;
    }

    private void Require(int count)
    {
        if (count > bytes.Length - Position)
        {
            throw new InvalidDataException("Git data ends early.");
        }
    }
}
