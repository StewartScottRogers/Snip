namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>A compressed file's bytes and how far they have been read. Reading past the end is <c>EOFError</c>.</summary>
/// <param name="bytes">The whole file.</param>
internal sealed class CompressedInput(byte[] bytes)
{
    /// <summary>Gets the index of the next byte to read.</summary>
    internal int Position { get; private set; }

    /// <summary>Gets a value indicating whether every byte has been read.</summary>
    internal bool IsAtEnd => Position == bytes.Length;

    /// <summary>Gets the bytes not read yet.</summary>
    internal ReadOnlySpan<byte> Unread => bytes.AsSpan(Position);

    /// <summary>Reads one byte.</summary>
    internal byte ReadByte()
    {
        int position = Position;
        if (position >= bytes.Length)
        {
            throw CompressedDataErrors.Truncated();
        }

        Position = position + 1;
        return bytes[position];
    }

    /// <summary>Reads <paramref name="count"/> bytes.</summary>
    /// <param name="count">How many.</param>
    internal ReadOnlySpan<byte> ReadBytes(int count)
    {
        if (count > bytes.Length - Position)
        {
            throw CompressedDataErrors.Truncated();
        }

        Position += count;
        return bytes.AsSpan(Position - count, count);
    }

    /// <summary>The bytes already read from <paramref name="start"/> on.</summary>
    /// <param name="start">The index of the first byte.</param>
    internal ReadOnlySpan<byte> ReadSince(int start) => bytes.AsSpan(start, Position - start);
}
