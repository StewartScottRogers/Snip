using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// Reads what the inputs hold. A file is binary when its first block holds a NUL byte, and binary files are compared block by
/// block, whatever their size; text is read whole, up to a limit.
/// </summary>
internal sealed class DiffContent(int blockSize, (int Bytes, int Lines) limits, DiffNames names, CancellationToken cancellation)
{
    private const int ChunkSize = 65536;

    /// <summary>Reads an input's first block and tells whether it holds a NUL byte.</summary>
    /// <param name="input">The input.</param>
    /// <returns><see langword="true"/> for a binary file.</returns>
    public bool IsBinary(DiffInput input)
    {
        byte[] block = new byte[blockSize];
        input.FirstBlock = block[..Fill(input, block)];
        return input.FirstBlock.AsSpan().Contains((byte)0);
    }

    /// <summary>Reads two inputs whose first blocks have been read and tells whether they hold the same bytes.</summary>
    /// <param name="old">The first input.</param>
    /// <param name="new">The second input.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    public bool HaveSameBytes(DiffInput old, DiffInput @new)
    {
        if (!old.FirstBlock.AsSpan().SequenceEqual(@new.FirstBlock))
        {
            return false;
        }

        byte[] first = new byte[ChunkSize];
        byte[] second = new byte[ChunkSize];
        while (true)
        {
            cancellation.ThrowIfCancellationRequested();
            int length = Fill(old, first);
            if (!first.AsSpan(0, length).SequenceEqual(second.AsSpan(0, Fill(@new, second))))
            {
                return false;
            }

            if (length == 0)
            {
                return true;
            }
        }
    }

    /// <summary>Reads a text input, whose first block has been read, to its end and splits it into lines.</summary>
    /// <param name="input">The input.</param>
    /// <param name="stripTrailingCr">Whether a CR before a newline is taken away.</param>
    /// <returns>Its lines.</returns>
    /// <exception cref="DiffTroubleException">It cannot be read, or is too large.</exception>
    public LineSet ReadLines(DiffInput input, bool stripTrailingCr)
    {
        using MemoryStream all = new();
        all.Write(input.FirstBlock);
        byte[] chunk = new byte[ChunkSize];
        for (int length = Fill(input, chunk); length > 0; length = Fill(input, chunk))
        {
            cancellation.ThrowIfCancellationRequested();
            if (all.Length + length > limits.Bytes)
            {
                throw Exhausted();
            }

            all.Write(chunk, 0, length);
        }

        byte[] content = all.ToArray();
        return content.AsSpan().Count((byte)'\n') > limits.Lines
            ? throw Exhausted()
            : LineSet.Split(stripTrailingCr ? WithoutTrailingCr(content) : content);
    }

    // Each CR that a newline follows goes; one alone stays.
    private static byte[] WithoutTrailingCr(byte[] content)
    {
        int length = 0;
        for (int index = 0; index < content.Length; index++)
        {
            if (content[index] != (byte)'\r' || index + 1 == content.Length || content[index + 1] != (byte)'\n')
            {
                content[length++] = content[index];
            }
        }

        return content[..length];
    }

    private static DiffTroubleException Exhausted() => new("diff: memory exhausted\n");

    private int Fill(DiffInput input, byte[] buffer)
    {
        try
        {
            return input.Content.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        }
        catch (IOException)
        {
            throw new DiffTroubleException($"diff: {names.InMessage(input.Name)}: Input/output error\n");
        }
    }
}
