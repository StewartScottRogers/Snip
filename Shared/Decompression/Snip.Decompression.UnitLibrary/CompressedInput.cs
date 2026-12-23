namespace Snip.Decompression;

/// <summary>
/// Compressed data read from a stream a block at a time, and how far a decoder has read it. Reading past the end is
/// <see cref="CompressedDataError.Truncated"/>.
/// </summary>
/// <param name="stream">The compressed data. The caller disposes it.</param>
public sealed class CompressedInput(Stream stream)
{
    private const int BlockSize = 64 * 1024;

    private byte[] buffer = new byte[BlockSize];
    private long bufferPosition;
    private int next;
    private int end;

    /// <summary>Gets how many bytes have been read.</summary>
    public long Position => bufferPosition + next;

    /// <summary>Gets a value indicating whether every byte has been read. Asking reads the stream when no byte is waiting.</summary>
    public bool IsAtEnd => !TryBuffer(1);

    /// <summary>Reads one byte.</summary>
    /// <returns>The byte.</returns>
    /// <exception cref="CompressedDataException">The data has ended.</exception>
    public byte ReadByte()
    {
        if (next == end)
        {
            Require(1);
        }

        return buffer[next++];
    }

    /// <summary>Reads <paramref name="count"/> bytes, all of which are held in memory: never pass a size that the data declares unless the format bounds it.</summary>
    /// <param name="count">How many.</param>
    /// <returns>The bytes, valid until the next read.</returns>
    /// <exception cref="CompressedDataException">The data ends before them.</exception>
    public ReadOnlySpan<byte> ReadBytes(int count)
    {
        Require(count);
        next += count;
        return buffer.AsSpan(next - count, count);
    }

    /// <summary>The next bytes, without reading them.</summary>
    /// <param name="count">How many.</param>
    /// <returns>The bytes, fewer when the data ends before them, valid until the next read.</returns>
    public ReadOnlySpan<byte> Peek(int count)
    {
        int available = TryBuffer(count) ? count : end - next;
        return buffer.AsSpan(next, available);
    }

    private void Require(int count)
    {
        if (!TryBuffer(count))
        {
            throw CompressedDataException.Truncated();
        }
    }

    private bool TryBuffer(int count)
    {
        int waiting = end - next;
        if (waiting >= count)
        {
            return true;
        }

        byte[] source = buffer;
        if (count > buffer.Length)
        {
            buffer = new byte[count];
        }

        source.AsSpan(next, waiting).CopyTo(buffer);
        bufferPosition += next;
        next = 0;
        end = waiting + stream.ReadAtLeast(buffer.AsSpan(waiting), count - waiting, throwOnEndOfStream: false);
        return end >= count;
    }
}
