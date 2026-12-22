namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// The decompressed bytes so far, which are also the window LZMA's matches copy from. Its memory grows with
/// what is written, never with a size the file merely declares, and writing past the maximum is <c>MemoryError</c>.
/// </summary>
/// <param name="maximumLength">The most bytes it holds.</param>
internal sealed class DecompressedOutput(int maximumLength)
{
    private byte[] buffer = [];

    /// <summary>Gets how many bytes have been written.</summary>
    internal int Length { get; private set; }

    /// <summary>Writes one byte.</summary>
    /// <param name="value">The byte.</param>
    internal void Write(byte value)
    {
        if (Length == buffer.Length)
        {
            Grow(1);
        }

        buffer[Length++] = value;
    }

    /// <summary>Writes <paramref name="value"/> <paramref name="count"/> times.</summary>
    /// <param name="value">The byte.</param>
    /// <param name="count">How many times.</param>
    internal void WriteRepeated(byte value, int count)
    {
        Reserve(count);
        buffer.AsSpan(Length, count).Fill(value);
        Length += count;
    }

    /// <summary>Writes <paramref name="bytes"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void Write(ReadOnlySpan<byte> bytes)
    {
        Reserve(bytes.Length);
        bytes.CopyTo(buffer.AsSpan(Length));
        Length += bytes.Length;
    }

    /// <summary>Writes again the <paramref name="count"/> bytes that start <paramref name="distance"/> bytes back; they may overlap what is being written.</summary>
    /// <param name="distance">How far back, at least 1 and at most <see cref="Length"/>.</param>
    /// <param name="count">How many bytes.</param>
    internal void CopyFromBack(int distance, int count)
    {
        Reserve(count);
        byte[] bytes = buffer;
        int end = Length + count;
        for (int index = Length; index < end; index++)
        {
            bytes[index] = bytes[index - distance];
        }

        Length = end;
    }

    /// <summary>The byte <paramref name="distance"/> bytes back.</summary>
    /// <param name="distance">1 for the last byte written.</param>
    internal byte FromBack(int distance) => buffer[Length - distance];

    /// <summary>The bytes written from <paramref name="start"/> on.</summary>
    /// <param name="start">The index of the first byte.</param>
    internal ReadOnlySpan<byte> WrittenSince(int start) => buffer.AsSpan(start, Length - start);

    /// <summary>Forgets every byte from <paramref name="length"/> on.</summary>
    /// <param name="length">How many bytes to keep.</param>
    internal void Truncate(int length) => Length = length;

    /// <summary>A copy of the bytes written.</summary>
    internal byte[] ToArray() => WrittenSince(0).ToArray();

    private void Reserve(int count)
    {
        if (count > buffer.Length - Length)
        {
            Grow(count);
        }
    }

    private void Grow(int count)
    {
        long needed = (long)Length + count;
        if (needed > maximumLength)
        {
            throw CompressedDataErrors.TooLong(maximumLength);
        }

        Array.Resize(ref buffer, (int)Math.Min(maximumLength, Math.Max(needed, Math.Max(4096, buffer.Length * 2L))));
    }
}
