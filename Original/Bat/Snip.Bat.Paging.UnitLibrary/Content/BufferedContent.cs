namespace Snip.Bat.Paging.Content;

/// <summary>
/// An input read through a buffer of the size bat 0.27.0's is, so that a read is made only when everything before it has been used.
/// Inputs that share a source, as each <c>-</c> does, share one of these: what one leaves, the next gets.
/// </summary>
/// <param name="read">Reads into the start of the buffer given and returns how many bytes it read, 0 at the end. It may wait for input.</param>
/// <param name="longestLine">The most bytes one line may have.</param>
public sealed class BufferedContent(Func<byte[], int> read, int longestLine)
{
    private const int BufferSize = 8 * 1024;

    private readonly byte[] buffer = new byte[BufferSize];
    private int start;
    private int end;

    /// <summary>Creates the content over a source, with lines as long as an array can be.</summary>
    /// <param name="read">Reads into the start of the buffer given and returns how many bytes it read, 0 at the end.</param>
    public BufferedContent(Func<byte[], int> read)
        : this(read, Array.MaxLength)
    {
    }

    /// <summary>Creates the content over bytes in memory.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The content.</returns>
    public static BufferedContent Of(byte[] bytes)
    {
        MemoryStream stream = new(bytes, writable: false);
        return new BufferedContent(buffer => stream.Read(buffer));
    }

    /// <summary>Gives what is in the buffer, after one read when that is nothing.</summary>
    /// <returns>The bytes, which stay in the buffer; none at the end of the input.</returns>
    internal ReadOnlySpan<byte> Peek()
    {
        if (start == end)
        {
            start = 0;
            end = 0;
            end = read(buffer);
        }

        return buffer.AsSpan(start, end - start);
    }

    /// <summary>Moves bytes to a line, up to and including a delimiter or to the end of the input.</summary>
    /// <param name="line">The line, which they are added to.</param>
    /// <param name="delimiter">The delimiter.</param>
    /// <returns><see langword="false"/> when there was nothing left.</returns>
    internal bool ReadUntil(List<byte> line, byte delimiter)
    {
        int before = line.Count;
        bool ended = false;
        while (!ended && !TakeUntil(line, delimiter, out ended))
        {
        }

        return line.Count > before;
    }

    /// <summary>Moves what is in the buffer to a line, up to and including a delimiter, after one read when that is nothing.</summary>
    /// <param name="line">The line, which the bytes are added to.</param>
    /// <param name="delimiter">The delimiter.</param>
    /// <param name="ended">Whether the input has ended.</param>
    /// <returns><see langword="true"/> when the delimiter was found.</returns>
    /// <exception cref="InvalidDataException">The line is longer than it may be.</exception>
    internal bool TakeUntil(List<byte> line, byte delimiter, out bool ended)
    {
        ReadOnlySpan<byte> available = Peek();
        ended = available.IsEmpty;
        int index = available.IndexOf(delimiter);
        ReadOnlySpan<byte> taken = index < 0 ? available : available[..(index + 1)];
        if (taken.Length > longestLine - line.Count)
        {
            throw new InvalidDataException($"A line is longer than {longestLine} bytes, the most that can be read.");
        }

        line.AddRange(taken);
        start += taken.Length;
        return index >= 0;
    }
}
