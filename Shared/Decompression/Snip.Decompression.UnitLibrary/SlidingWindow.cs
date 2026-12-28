namespace Snip.Decompression;

/// <summary>
/// The last decompressed bytes, which LZMA's and Zstandard's matches copy from and from which the caller takes what is new. Its memory
/// grows with what is written, up to the window's size, never with a size that the data merely declares.
/// </summary>
/// <param name="declaredSize">The most bytes back that the data says a match may copy from.</param>
/// <param name="mostHeld">The most bytes to hold, at least <see cref="SmallestLimit"/>.</param>
internal sealed class SlidingWindow(uint declaredSize, int mostHeld = SlidingWindow.MostHeld)
{
    /// <summary>How many new bytes to write before they are taken. A write may go past it, up to <see cref="SmallestLimit"/> new bytes in all.</summary>
    internal const int SegmentSize = 64 * 1024;

    /// <summary>The least a window may hold: room for the new bytes, however small the declared size.</summary>
    internal const int SmallestLimit = 2 * SegmentSize;

    /// <summary>The most bytes a window holds, 1 GiB. The formats allow 4 GiB, more than an array can hold.</summary>
    internal const int MostHeld = 1 << 30;

    private const int FirstCapacity = 4096;

    private readonly int limit = (int)Math.Clamp(declaredSize, SmallestLimit, (uint)mostHeld);

    /// <summary>A ring once it is <see cref="limit"/> long; before that it is filled only once and then grows.</summary>
    private byte[] buffer = [];
    private int position;
    private long taken;

    /// <summary>Gets how many bytes have been written since the window was last emptied.</summary>
    internal long Length { get; private set; }

    /// <summary>Gets a value indicating whether it is time to take the new bytes.</summary>
    internal bool HasFullSegment => Length - taken >= SegmentSize;

    /// <summary>Forgets every byte. All of them must have been taken.</summary>
    internal void Clear()
    {
        position = 0;
        taken = 0;
        Length = 0;
    }

    /// <summary>Writes one byte.</summary>
    /// <param name="value">The byte.</param>
    internal void Write(byte value)
    {
        if (position == buffer.Length)
        {
            MakeRoom();
        }

        buffer[position++] = value;
        Length++;
    }

    /// <summary>Writes <paramref name="bytes"/>; with the bytes not yet taken they must not be more than <see cref="SmallestLimit"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void Write(ReadOnlySpan<byte> bytes)
    {
        while (!bytes.IsEmpty)
        {
            if (position == buffer.Length)
            {
                MakeRoom();
            }

            int count = Math.Min(bytes.Length, buffer.Length - position);
            bytes[..count].CopyTo(buffer.AsSpan(position));
            bytes = bytes[count..];
            position += count;
            Length += count;
        }
    }

    /// <summary>Writes again bytes written before; they may overlap what is being written.</summary>
    /// <param name="distance">How far back they start: 0 for the last byte written.</param>
    /// <param name="count">How many bytes.</param>
    /// <exception cref="CompressedDataException">The bytes are outside the window.</exception>
    internal void CopyFromBack(uint distance, int count)
    {
        ThrowUnlessHeld(distance);
        int back = (int)distance + 1;
        int start = position;
        if (back > start || count > buffer.Length - start)
        {
            CopyAcrossTheEnd(back, count);
            return;
        }

        byte[] bytes = buffer;
        for (int index = start; index < start + count; index++)
        {
            bytes[index] = bytes[index - back];
        }

        position = start + count;
        Length += count;
    }

    /// <summary>The byte <paramref name="back"/> bytes back, which must be held.</summary>
    /// <param name="back">1 for the last byte written.</param>
    internal byte FromBack(int back)
    {
        int index = position - back;
        return buffer[index < 0 ? index + buffer.Length : index];
    }

    /// <summary>Takes the bytes written since the last time, in at most two segments, each valid until the next write.</summary>
    internal IEnumerable<ReadOnlyMemory<byte>> TakeNew()
    {
        int count = (int)(Length - taken);
        taken = Length;
        int beforeTheEnd = count - position;
        if (beforeTheEnd > 0)
        {
            yield return buffer.AsMemory(buffer.Length - beforeTheEnd);
            count = position;
        }

        if (count > 0)
        {
            yield return buffer.AsMemory(position - count, count);
        }
    }

    private void ThrowUnlessHeld(uint distance)
    {
        if (distance >= Length || distance >= declaredSize)
        {
            throw CompressedDataException.Corrupt();
        }

        if (distance >= limit)
        {
            throw CompressedDataException.WindowTooLarge(limit);
        }
    }

    private void CopyAcrossTheEnd(int back, int count)
    {
        for (int index = 0; index < count; index++)
        {
            Write(FromBack(back));
        }
    }

    /// <summary>Makes room at the position, which is the buffer's end: grows the buffer, or goes on at its start over the oldest bytes.</summary>
    private void MakeRoom()
    {
        if (buffer.Length < limit)
        {
            Array.Resize(ref buffer, (int)Math.Min(limit, Math.Max(FirstCapacity, buffer.Length * 2L)));
        }
        else
        {
            position = 0;
        }
    }
}
