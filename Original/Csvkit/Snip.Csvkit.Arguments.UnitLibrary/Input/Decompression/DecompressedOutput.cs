namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// The text a file has decompressed to so far. Its memory grows with what is written, never with a size the file merely
/// declares, and writing past the maximum is <c>MemoryError</c>.
/// </summary>
/// <param name="maximumLength">The most bytes it holds.</param>
internal sealed class DecompressedOutput(int maximumLength)
{
    private byte[] buffer = [];

    /// <summary>Gets how many bytes have been written.</summary>
    internal int Length { get; private set; }

    /// <summary>Writes the text of a stream as it is decoded, so that no more is decoded once it is too long.</summary>
    /// <param name="segments">The text's segments.</param>
    internal void Write(IEnumerable<ReadOnlyMemory<byte>> segments)
    {
        foreach (ReadOnlyMemory<byte> segment in segments)
        {
            Write(segment.Span);
        }
    }

    /// <summary>Writes <paramref name="bytes"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void Write(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > buffer.Length - Length)
        {
            Grow(bytes.Length);
        }

        bytes.CopyTo(buffer.AsSpan(Length));
        Length += bytes.Length;
    }

    /// <summary>Forgets every byte from <paramref name="length"/> on.</summary>
    /// <param name="length">How many bytes to keep.</param>
    internal void Truncate(int length) => Length = length;

    /// <summary>A copy of the bytes written.</summary>
    internal byte[] ToArray() => buffer[..Length];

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
